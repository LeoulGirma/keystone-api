using System.Net;
using System.Net.Http.Json;
using Keystone.Api.Data;
using Keystone.Api.Features.ApiKeys.Create;
using Keystone.Api.Features.ApiKeys.List;
using Keystone.Tests.Integration.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class ApiKeysTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ApiKeysTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_ApiKey_Returns_Prefix_And_PlainText_Once()
    {
        var client = _factory.CreateClient();
        var email = $"key-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Key Org");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var createResponse = await authClient.PostAsJsonAsync($"/api/orgs/{orgId}/apikeys", new CreateApiKeyRequest("Primary", 7));
        createResponse.EnsureSuccessStatusCode();
        var created = await createResponse.Content.ReadFromJsonAsync<CreateApiKeyResponse>();

        Assert.NotNull(created);
        Assert.False(string.IsNullOrWhiteSpace(created!.PlainTextKey));
        Assert.StartsWith(created.Prefix, created.PlainTextKey);

        var listResponse = await authClient.GetAsync($"/api/orgs/{orgId}/apikeys");
        listResponse.EnsureSuccessStatusCode();
        var list = await listResponse.Content.ReadFromJsonAsync<List<ApiKeyListItemResponse>>();

        Assert.NotNull(list);
        Assert.Contains(list!, k => k.ApiKeyId == created.ApiKeyId);
    }

    [Fact]
    public async Task ApiKey_Can_Call_Secured_Endpoint_And_Updates_LastUsed()
    {
        var client = _factory.CreateClient();
        var email = $"key2-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Key Org 2");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var createResponse = await authClient.PostAsJsonAsync($"/api/orgs/{orgId}/apikeys", new CreateApiKeyRequest("Automation", null));
        createResponse.EnsureSuccessStatusCode();
        var created = await createResponse.Content.ReadFromJsonAsync<CreateApiKeyResponse>();
        Assert.NotNull(created);

        var apiClient = _factory.CreateClient();
        apiClient.DefaultRequestHeaders.Add("XApiKey", created!.PlainTextKey);
        var securedResponse = await apiClient.GetAsync("/api/orgs");
        Assert.Equal(HttpStatusCode.OK, securedResponse.StatusCode);

        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var key = db.ApiKeys.First(k => k.Id == created.ApiKeyId);
        Assert.NotNull(key.LastUsedAt);
    }
}
