using Microsoft.AspNetCore.Authentication;

namespace Keystone.Api.Infrastructure.Auth.ApiKey;

public sealed class ApiKeySchemeOptions : AuthenticationSchemeOptions
{
    public string HeaderName { get; set; } = "XApiKey";
}