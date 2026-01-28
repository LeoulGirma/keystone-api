using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.ApiKeys.Revoke;

public static class RevokeApiKeyEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/apikeys/{apiKeyId:guid}", Handle)
            .RequireAuthorization("UserOnly")
            .RequireAuthorization("OrgAdminOrOwner");
    }

    private static async Task<Results<NoContent, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid apiKeyId,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var apiKey = await dbContext.ApiKeys
            .FirstOrDefaultAsync(k => k.Id == apiKeyId, cancellationToken);

        if (apiKey is null)
        {
            return Result<bool>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "API key not found.")
                .ToHttpNoContentWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is null)
        {
            return Result<bool>
                .Fail(StatusCodes.Status401Unauthorized, "Unauthorized", "Authentication required.")
                .ToHttpNoContentWithAuth(context);
        }

        var isAdmin = await AccessChecks.IsOrgAdminOrOwnerAsync(dbContext, apiKey.OrganizationId, userId.Value, cancellationToken);
        if (!isAdmin)
        {
            return Result<bool>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpNoContentWithAuth(context);
        }

        apiKey.IsDeleted = true;
        apiKey.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>
            .Ok(true)
            .ToHttpNoContentWithAuth(context);
    }
}
