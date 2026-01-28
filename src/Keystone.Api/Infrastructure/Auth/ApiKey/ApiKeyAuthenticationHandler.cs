using System.Security.Claims;
using System.Text.Encodings.Web;
using Keystone.Api.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

#pragma warning disable CS0618
namespace Keystone.Api.Infrastructure.Auth.ApiKey;

public sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeySchemeOptions>
{
    private readonly AppDbContext _dbContext;
    private readonly ISystemClock _clock;

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeySchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ISystemClock clock,
        AppDbContext dbContext)
        : base(options, logger, encoder, clock)
    {
        _clock = clock;
        _dbContext = dbContext;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Options.HeaderName, out var values))
        {
            return AuthenticateResult.NoResult();
        }

        var provided = values.ToString();
        if (string.IsNullOrWhiteSpace(provided))
        {
            return AuthenticateResult.Fail("Missing API key");
        }

        var hash = ApiKeyHasher.Hash(provided);
        var apiKey = await _dbContext.ApiKeys
            .FirstOrDefaultAsync(k => k.KeyHash == hash && !k.IsDeleted);

        if (apiKey is null)
        {
            return AuthenticateResult.Fail("Invalid API key");
        }

        var now = _clock.UtcNow;
        if (apiKey.ExpiresAt is not null && apiKey.ExpiresAt <= now)
        {
            return AuthenticateResult.Fail("API key expired");
        }

        apiKey.LastUsedAt = now;
        await _dbContext.SaveChangesAsync();

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, apiKey.Id.ToString()),
            new Claim("apiKeyId", apiKey.Id.ToString()),
            new Claim("auth_type", "ApiKey"),
            new Claim("orgId", apiKey.OrganizationId.ToString()),
            new Claim("orgRole", "Owner")
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }
}
#pragma warning restore CS0618
