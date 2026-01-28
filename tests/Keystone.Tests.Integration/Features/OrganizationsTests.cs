using System.Net;
using System.Net.Http.Json;
using Keystone.Api.Features.Organizations.Create;
using Keystone.Api.Features.Organizations.List;
using Keystone.Tests.Integration.Infrastructure;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class OrganizationsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public OrganizationsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_Organization_Is_Idempotent()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"org-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);

        var idempotencyKey = Guid.NewGuid().ToString("N");
        var request = new CreateOrganizationRequest("Acme Org");

        var first = new HttpRequestMessage(HttpMethod.Post, "/api/orgs")
        {
            Content = JsonContent.Create(request)
        };
        first.Headers.Add("IdempotencyKey", idempotencyKey);

        var firstResponse = await authClient.SendAsync(first);
        firstResponse.EnsureSuccessStatusCode();
        var firstPayload = await firstResponse.Content.ReadFromJsonAsync<CreateOrganizationResponse>();

        var second = new HttpRequestMessage(HttpMethod.Post, "/api/orgs")
        {
            Content = JsonContent.Create(request)
        };
        second.Headers.Add("IdempotencyKey", idempotencyKey);

        var secondResponse = await authClient.SendAsync(second);
        secondResponse.EnsureSuccessStatusCode();
        var secondPayload = await secondResponse.Content.ReadFromJsonAsync<CreateOrganizationResponse>();

        Assert.NotNull(firstPayload);
        Assert.NotNull(secondPayload);
        Assert.Equal(firstPayload!.OrgId, secondPayload!.OrgId);
    }

    [Fact]
    public async Task Delete_Organization_Soft_Deletes_And_Hides_From_List()
    {
        var client = _factory.CreateClient();
        var email = $"orgdel-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);

        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Delete Org");
        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var deleteResponse = await authClient.DeleteAsync($"/api/orgs/{orgId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var listResponse = await authClient.GetAsync("/api/orgs");
        listResponse.EnsureSuccessStatusCode();
        var list = await listResponse.Content.ReadFromJsonAsync<List<OrganizationListItemResponse>>();

        Assert.NotNull(list);
        Assert.DoesNotContain(list!, item => item.OrgId == orgId);
    }
}