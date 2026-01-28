using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Results;
using Keystone.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Organizations.Delete;

public static class DeleteOrganizationEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/orgs/{orgId:guid}", Handle)
            .RequireAuthorization("OrgAdminOrOwner");
    }

    private static async Task<Results<NoContent, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!AccessChecks.HasOrgScope(currentUser, orgId))
        {
            return Result<bool>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpNoContentWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var isAdmin = await AccessChecks.IsOrgAdminOrOwnerAsync(dbContext, orgId, userId.Value, cancellationToken);
            if (!isAdmin)
            {
                return Result<bool>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpNoContentWithAuth(context);
            }
        }

        var org = await dbContext.Organizations.FirstOrDefaultAsync(o => o.Id == orgId, cancellationToken);
        if (org is null)
        {
            return Result<bool>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Organization not found.")
                .ToHttpNoContentWithAuth(context);
        }

        org.IsDeleted = true;
        org.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>
            .Ok(true)
            .ToHttpNoContentWithAuth(context);
    }
}
