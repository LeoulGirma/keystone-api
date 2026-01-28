using System.Net.Http.Headers;
using System.Net.Http.Json;
using Keystone.Api.Features.Auth.Login;
using Keystone.Api.Features.Auth.Register;
using Keystone.Api.Features.Organizations.Create;

namespace Keystone.Tests.Integration.Infrastructure;

public static class TestHelpers
{
    public static async Task<string> RegisterAndLoginAsync(HttpClient client, string email, string password)
    {
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, password));
        if (!registerResponse.IsSuccessStatusCode)
        {
            var body = await registerResponse.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Register failed: {(int)registerResponse.StatusCode} {body}");
        }

        return await LoginAsync(client, email, password);
    }

    public static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        if (login is null)
        {
            throw new InvalidOperationException("Login response missing.");
        }

        return login.AccessToken;
    }

    public static HttpClient CreateAuthenticatedClient(ApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<Guid> CreateOrganizationAsync(HttpClient client, string name, string? idempotencyKey = null)
    {
        var request = new CreateOrganizationRequest(name);
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/orgs")
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            httpRequest.Headers.Add("IdempotencyKey", idempotencyKey);
        }

        var response = await client.SendAsync(httpRequest);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Create org failed: {(int)response.StatusCode} {body}");
        }
        var payload = await response.Content.ReadFromJsonAsync<CreateOrganizationResponse>();
        if (payload is null)
        {
            throw new InvalidOperationException("Create org response missing.");
        }

        return payload.OrgId;
    }
}
