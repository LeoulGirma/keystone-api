using Keystone.Api.Infrastructure.Auth;

namespace Keystone.Api.Infrastructure.Logging;

public sealed class LogEnrichmentMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<LogEnrichmentMiddleware> _logger;

    public LogEnrichmentMiddleware(RequestDelegate next, ILogger<LogEnrichmentMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context, CurrentUserAccessor currentUser)
    {
        var scope = new Dictionary<string, object?>
        {
            ["TraceId"] = context.TraceIdentifier,
            ["UserId"] = currentUser.UserId,
            ["OrgId"] = currentUser.OrganizationId
        };

        using (_logger.BeginScope(scope))
        {
            await _next(context);
        }
    }
}