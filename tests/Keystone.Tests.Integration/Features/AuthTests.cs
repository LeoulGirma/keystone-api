using System.Net;
using System.Net.Http.Json;
using Keystone.Api.Features.Auth.Login;
using Keystone.Api.Features.Auth.Register;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Tests.Integration.Infrastructure;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class AuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AuthTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_Login_Allows_Secured_Endpoint()
    {
        var client = _factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, password));
        registerResponse.EnsureSuccessStatusCode();

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        loginResponse.EnsureSuccessStatusCode();
        var login = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login!.AccessToken));

        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, login.AccessToken);
        var securedResponse = await authClient.GetAsync("/api/orgs");

        Assert.Equal(HttpStatusCode.OK, securedResponse.StatusCode);
    }

    [Fact]
    public async Task Login_With_Invalid_Password_Returns_Validation_Error()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("test@example.com", "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();

        Assert.NotNull(error);
        Assert.Equal("ValidationError", error!.ErrorCode);
        Assert.True(error.Errors?.ContainsKey("Password"));
    }
}