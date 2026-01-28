using System.Security.Claims;

namespace Keystone.Api.Infrastructure.Auth;

public sealed class CurrentUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    public string? AuthType => GetClaim("auth_type");

    public Guid? UserId
    {
        get
        {
            if (string.Equals(AuthType, "ApiKey", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var value = GetClaim("userId") ?? GetClaim("sub") ?? GetClaim(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var parsed) ? parsed : null;
        }
    }

    public Guid? ApiKeyId
    {
        get
        {
            if (!string.Equals(AuthType, "ApiKey", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var value = GetClaim("apiKeyId") ?? GetClaim(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var parsed) ? parsed : null;
        }
    }

    public Guid? ActorId
    {
        get
        {
            var value = GetClaim(ClaimTypes.NameIdentifier) ?? GetClaim("sub") ?? GetClaim("apiKeyId") ?? GetClaim("userId");
            return Guid.TryParse(value, out var parsed) ? parsed : null;
        }
    }

    public Guid? OrganizationId
    {
        get
        {
            var value = GetClaim("orgId");
            return Guid.TryParse(value, out var parsed) ? parsed : null;
        }
    }

    public string? OrgRole => GetClaim("orgRole");

    private string? GetClaim(string claimType)
    {
        return _httpContextAccessor.HttpContext?.User?.FindFirst(claimType)?.Value;
    }
}
