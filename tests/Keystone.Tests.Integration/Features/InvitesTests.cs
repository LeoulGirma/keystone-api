using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Keystone.Api.Data;
using Keystone.Api.Features.Invites.Accept;
using Keystone.Api.Features.Invites.Create;
using Keystone.Api.Features.Invites.List;
using Keystone.Api.Infrastructure.Background;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Tests.Integration.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class InvitesTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public InvitesTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Accept_Invite_Creates_Membership_Outbox_And_Audit()
    {
        var client = _factory.CreateClient();
        var email = $"inviter-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Invite Org");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var inviteId = await ApiSteps.CreateInviteAsync(authClient, orgId, $"invited-{Guid.NewGuid():N}@example.com", 24);
        var acceptRequest = new AcceptInviteRequest(inviteId.ToString("N"), "P@ssw0rd123");
        var acceptResponse = await client.PostAsJsonAsync("/api/invites/accept", acceptRequest);
        acceptResponse.EnsureSuccessStatusCode();

        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.True(db.Memberships.Any(m => m.OrganizationId == orgId));
        Assert.True(db.OutboxEvents.Any(o => o.Type == "InviteAccepted"));
        var inviteAudit = db.AuditEvents.FirstOrDefault(a =>
            a.EntityType == "Invite" &&
            a.Action == "InviteAccepted" &&
            a.EntityId == inviteId.ToString());
        Assert.NotNull(inviteAudit);
        Assert.NotNull(inviteAudit!.MetadataJson);
        using var doc = JsonDocument.Parse(inviteAudit.MetadataJson);
        Assert.Equal("InviteToken", doc.RootElement.GetProperty("acceptedVia").GetString());
        Assert.Equal(orgId.ToString(), doc.RootElement.GetProperty("orgId").GetString());
        Assert.True(doc.RootElement.TryGetProperty("inviteId", out _));
    }

    [Fact]
    public async Task Accept_Invite_Idempotency_Returns_Same_Response()
    {
        var client = _factory.CreateClient();
        var email = $"inviter2-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Invite Org 2");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var inviteId = await ApiSteps.CreateInviteAsync(authClient, orgId, $"invited2-{Guid.NewGuid():N}@example.com", 24);
        var request = new AcceptInviteRequest(inviteId.ToString("N"), "P@ssw0rd123");

        var idempotencyKey = Guid.NewGuid().ToString("N");
        var first = new HttpRequestMessage(HttpMethod.Post, "/api/invites/accept")
        {
            Content = JsonContent.Create(request)
        };
        first.Headers.Add("IdempotencyKey", idempotencyKey);

        var firstResponse = await client.SendAsync(first);
        firstResponse.EnsureSuccessStatusCode();
        var firstPayload = await firstResponse.Content.ReadFromJsonAsync<AcceptInviteResponse>();

        var second = new HttpRequestMessage(HttpMethod.Post, "/api/invites/accept")
        {
            Content = JsonContent.Create(request)
        };
        second.Headers.Add("IdempotencyKey", idempotencyKey);

        var secondResponse = await client.SendAsync(second);
        secondResponse.EnsureSuccessStatusCode();
        var secondPayload = await secondResponse.Content.ReadFromJsonAsync<AcceptInviteResponse>();

        Assert.NotNull(firstPayload);
        Assert.NotNull(secondPayload);
        Assert.Equal(firstPayload!.UserId, secondPayload!.UserId);

        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var membershipCount = db.Memberships.Count(m => m.OrganizationId == orgId && m.UserId == firstPayload.UserId);
        Assert.Equal(1, membershipCount);

        var inviteIdString = inviteId.ToString();
        var outboxCount = db.OutboxEvents.Count(o => o.Type == "InviteAccepted" && o.PayloadJson.Contains(inviteIdString));
        Assert.Equal(1, outboxCount);

        var auditCount = db.AuditEvents.Count(a => a.EntityType == "Invite" && a.Action == "InviteAccepted" && a.EntityId == inviteIdString);
        Assert.Equal(1, auditCount);
    }

    [Fact]
    public async Task Accept_Invite_Already_Accepted_Returns_409()
    {
        var client = _factory.CreateClient();
        var email = $"inviter2b-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Invite Org 2B");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var inviteId = await ApiSteps.CreateInviteAsync(authClient, orgId, $"invited2b-{Guid.NewGuid():N}@example.com", 24);
        var request = new AcceptInviteRequest(inviteId.ToString("N"), "P@ssw0rd123");
        var firstResponse = await client.PostAsJsonAsync("/api/invites/accept", request);
        firstResponse.EnsureSuccessStatusCode();
        var payload = await firstResponse.Content.ReadFromJsonAsync<AcceptInviteResponse>();
        Assert.NotNull(payload);

        var secondResponse = await client.PostAsJsonAsync("/api/invites/accept", request);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        var error = await secondResponse.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal("InviteAlreadyAccepted", error!.ErrorCode);

        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var membershipCount = db.Memberships.Count(m => m.OrganizationId == orgId && m.UserId == payload!.UserId);
        Assert.Equal(1, membershipCount);

        var inviteIdString = inviteId.ToString();
        var outboxCount = db.OutboxEvents.Count(o => o.Type == "InviteAccepted" && o.PayloadJson.Contains(inviteIdString));
        Assert.Equal(1, outboxCount);
        var auditCount = db.AuditEvents.Count(a => a.EntityType == "Invite" && a.Action == "InviteAccepted" && a.EntityId == inviteIdString);
        Assert.Equal(1, auditCount);
    }

    [Fact]
    public async Task Create_Invite_Then_List_Returns_It()
    {
        var client = _factory.CreateClient();
        var email = $"inviter3-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Invite Org 3");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var inviteId = await ApiSteps.CreateInviteAsync(authClient, orgId, $"invited3-{Guid.NewGuid():N}@example.com", 24);
        var otherOrgId = await TestHelpers.CreateOrganizationAsync(authClient, "Invite Org 3B");
        var otherInviteId = await ApiSteps.CreateInviteAsync(authClient, otherOrgId, $"invited3b-{Guid.NewGuid():N}@example.com", 24);
        var listResponse = await authClient.GetAsync($"/api/orgs/{orgId}/invites");
        listResponse.EnsureSuccessStatusCode();
        var invites = await listResponse.Content.ReadFromJsonAsync<List<InviteListItemResponse>>();
        Assert.NotNull(invites);
        Assert.Contains(invites!, i => i.InviteId == inviteId);
        Assert.DoesNotContain(invites!, i => i.InviteId == otherInviteId);

        using (var scope = _factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var invite = await db.Invites.FindAsync(inviteId);
            Assert.NotNull(invite);
            Assert.NotNull(invite!.TokenHash);
            Assert.NotEqual(inviteId.ToString("N"), invite.TokenHash);
            Assert.Null(invite.AcceptedAt);

            var createdAudit = db.AuditEvents.FirstOrDefault(a =>
                a.EntityType == "Invite" &&
                a.Action == "InviteCreated" &&
                a.EntityId == inviteId.ToString());
            Assert.NotNull(createdAudit);
        }
    }

    [Fact]
    public async Task Create_Invite_Idempotency_Replay_Returns_Same_Response()
    {
        var client = _factory.CreateClient();
        var email = $"inviter4-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Invite Org 4");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var request = new CreateInviteRequest($"invited4-{Guid.NewGuid():N}@example.com", 24);
        var idempotencyKey = Guid.NewGuid().ToString("N");

        var first = new HttpRequestMessage(HttpMethod.Post, $"/api/orgs/{orgId}/invites")
        {
            Content = JsonContent.Create(request)
        };
        first.Headers.Add("IdempotencyKey", idempotencyKey);

        var firstResponse = await authClient.SendAsync(first);
        firstResponse.EnsureSuccessStatusCode();
        var firstBody = await firstResponse.Content.ReadAsStringAsync();

        var second = new HttpRequestMessage(HttpMethod.Post, $"/api/orgs/{orgId}/invites")
        {
            Content = JsonContent.Create(request)
        };
        second.Headers.Add("IdempotencyKey", idempotencyKey);

        var secondResponse = await authClient.SendAsync(second);
        secondResponse.EnsureSuccessStatusCode();
        var secondBody = await secondResponse.Content.ReadAsStringAsync();

        Assert.Equal(firstBody, secondBody);
    }

    [Fact]
    public async Task Create_Invite_Idempotency_Conflict_Returns_409()
    {
        var client = _factory.CreateClient();
        var email = $"inviter5-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Invite Org 5");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var idempotencyKey = Guid.NewGuid().ToString("N");
        var first = new HttpRequestMessage(HttpMethod.Post, $"/api/orgs/{orgId}/invites")
        {
            Content = JsonContent.Create(new CreateInviteRequest($"invited5-{Guid.NewGuid():N}@example.com", 24))
        };
        first.Headers.Add("IdempotencyKey", idempotencyKey);
        var firstResponse = await authClient.SendAsync(first);
        firstResponse.EnsureSuccessStatusCode();

        var second = new HttpRequestMessage(HttpMethod.Post, $"/api/orgs/{orgId}/invites")
        {
            Content = JsonContent.Create(new CreateInviteRequest($"invited6-{Guid.NewGuid():N}@example.com", 24))
        };
        second.Headers.Add("IdempotencyKey", idempotencyKey);
        var secondResponse = await authClient.SendAsync(second);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        var error = await secondResponse.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal("IdempotencyKeyReuse", error!.ErrorCode);
    }

    [Fact]
    public async Task Accept_Invalid_Token_Returns_404_InvalidInviteToken()
    {
        var client = _factory.CreateClient();
        var request = new AcceptInviteRequest(Guid.NewGuid().ToString("N"), "P@ssw0rd123");
        var response = await client.PostAsJsonAsync("/api/invites/accept", request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal("InvalidInviteToken", error!.ErrorCode);
    }

    [Fact]
    public async Task Accept_Expired_Invite_Returns_410_InviteExpired()
    {
        var client = _factory.CreateClient();
        var email = $"inviter6-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Invite Org 6");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var inviteId = await ApiSteps.CreateInviteAsync(authClient, orgId, $"invited7-{Guid.NewGuid():N}@example.com", 1);
        using (var scope = _factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var invite = await db.Invites.FindAsync(inviteId);
            Assert.NotNull(invite);
            invite!.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-5);
            await db.SaveChangesAsync();
        }

        var request = new AcceptInviteRequest(inviteId.ToString("N"), "P@ssw0rd123");
        var response = await client.PostAsJsonAsync("/api/invites/accept", request);
        Assert.Equal((HttpStatusCode)410, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal("InviteExpired", error!.ErrorCode);
    }

    [Fact]
    public async Task Outbox_Processor_Marks_InviteAccepted_As_Processed()
    {
        var client = _factory.CreateClient();
        var email = $"inviter7-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Invite Org 7");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var inviteId = await ApiSteps.CreateInviteAsync(authClient, orgId, $"invited8-{Guid.NewGuid():N}@example.com", 24);
        var acceptRequest = new AcceptInviteRequest(inviteId.ToString("N"), "P@ssw0rd123");
        var acceptResponse = await client.PostAsJsonAsync("/api/invites/accept", acceptRequest);
        acceptResponse.EnsureSuccessStatusCode();

        using (var scope = _factory.CreateScope())
        {
            var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
            await processor.ProcessOnceAsync(CancellationToken.None);
        }

        using (var scope = _factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var processed = db.OutboxEvents.FirstOrDefault(o => o.Type == "InviteAccepted" && o.ProcessedAt != null);
            Assert.NotNull(processed);
            Assert.Equal(0, processed!.Attempts);
        }
    }

    [Fact]
    public async Task Create_Invite_Without_Auth_Returns_401()
    {
        var client = _factory.CreateClient();
        var orgId = Guid.NewGuid();
        var request = new CreateInviteRequest($"invited9-{Guid.NewGuid():N}@example.com", 24);
        var response = await client.PostAsJsonAsync($"/api/orgs/{orgId}/invites", request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Member_Role_Cannot_Create_Or_List_Invites_Returns_403()
    {
        var client = _factory.CreateClient();
        var ownerEmail = $"owner-{Guid.NewGuid():N}@example.com";
        var ownerPassword = "P@ssw0rd123";
        var ownerToken = await TestHelpers.RegisterAndLoginAsync(client, ownerEmail, ownerPassword);
        var ownerClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);
        var orgId = await TestHelpers.CreateOrganizationAsync(ownerClient, "Invite Org Member");
        var refreshedOwnerToken = await TestHelpers.LoginAsync(client, ownerEmail, ownerPassword);
        ownerClient = TestHelpers.CreateAuthenticatedClient(_factory, refreshedOwnerToken);

        var inviteeEmail = $"member-{Guid.NewGuid():N}@example.com";
        var inviteId = await ApiSteps.CreateInviteAsync(ownerClient, orgId, inviteeEmail, 24);
        var acceptRequest = new AcceptInviteRequest(inviteId.ToString("N"), "P@ssw0rd123");
        var acceptResponse = await client.PostAsJsonAsync("/api/invites/accept", acceptRequest);
        acceptResponse.EnsureSuccessStatusCode();

        var memberToken = await TestHelpers.LoginAsync(client, inviteeEmail, "P@ssw0rd123");
        var memberClient = TestHelpers.CreateAuthenticatedClient(_factory, memberToken);

        var createResponse = await memberClient.PostAsJsonAsync(
            $"/api/orgs/{orgId}/invites",
            new CreateInviteRequest($"invited-member-{Guid.NewGuid():N}@example.com", 24));
        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
        var createError = await createResponse.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(createError);
        Assert.False(string.IsNullOrWhiteSpace(createError!.TraceId));
        Assert.False(string.IsNullOrWhiteSpace(createError.ErrorCode));

        var listResponse = await memberClient.GetAsync($"/api/orgs/{orgId}/invites");
        Assert.Equal(HttpStatusCode.Forbidden, listResponse.StatusCode);
    }
}
