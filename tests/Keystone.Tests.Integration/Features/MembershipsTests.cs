using System.Net;
using System.Net.Http.Json;
using Keystone.Api.Data;
using Keystone.Api.Features.Invites.Accept;
using Keystone.Api.Features.Memberships.ChangeRole;
using Keystone.Api.Features.Memberships.List;
using Keystone.Tests.Integration.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class MembershipsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public MembershipsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Owner_Can_List_Members()
    {
        var client = _factory.CreateClient();
        var email = $"member-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Members Org");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var response = await authClient.GetAsync($"/api/orgs/{orgId}/members");
        response.EnsureSuccessStatusCode();

        var members = await response.Content.ReadFromJsonAsync<List<MemberListItemResponse>>();
        Assert.NotNull(members);
        Assert.Single(members!);
    }

    [Fact]
    public async Task Role_Change_Writes_Audit_Event()
    {
        var client = _factory.CreateClient();
        var email = $"owner-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var ownerToken = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var ownerClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);
        var orgId = await TestHelpers.CreateOrganizationAsync(ownerClient, "Role Org");

        var refreshedToken = await TestHelpers.LoginAsync(client, email, password);
        ownerClient = TestHelpers.CreateAuthenticatedClient(_factory, refreshedToken);

        var inviteId = await ApiSteps.CreateInviteAsync(ownerClient, orgId, $"invite-{Guid.NewGuid():N}@example.com", 24);
        var acceptRequest = new AcceptInviteRequest(inviteId.ToString("N"), "P@ssw0rd123");
        var acceptResponse = await client.PostAsJsonAsync("/api/invites/accept", acceptRequest);
        acceptResponse.EnsureSuccessStatusCode();

        var newUser = await acceptResponse.Content.ReadFromJsonAsync<AcceptInviteResponse>();
        Assert.NotNull(newUser);

        var changeRequest = new ChangeMemberRoleRequest("Admin");
        var changeResponse = await ownerClient.PatchAsJsonAsync($"/api/orgs/{orgId}/members/{newUser!.UserId}/role", changeRequest);
        Assert.Equal(HttpStatusCode.NoContent, changeResponse.StatusCode);

        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var auditExists = db.AuditEvents.Any(a => a.EntityType == "Membership");

        Assert.True(auditExists);
    }
}