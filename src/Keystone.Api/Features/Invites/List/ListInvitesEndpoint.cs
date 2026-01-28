using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Invites.List;

public static class ListInvitesEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/orgs/{orgId:guid}/invites", Handle)
            .RequireAuthorization("OrgAdminOrOwner");
    }

    private static async Task<Results<Ok<List<InviteListItemResponse>>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!AccessChecks.HasOrgScope(currentUser, orgId))
        {
            return Result<List<InviteListItemResponse>>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpOkWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var isAdmin = await AccessChecks.IsOrgAdminOrOwnerAsync(dbContext, orgId, userId.Value, cancellationToken);
            if (!isAdmin)
            {
                return Result<List<InviteListItemResponse>>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpOkWithAuth(context);
            }
        }

        var invites = await dbContext.Invites
            .Where(i => i.OrganizationId == orgId)
            .OrderByIdDescending()
            .Select(MappingExpressions.InviteListItem)
            .ToListAsync(cancellationToken);

        return Result<List<InviteListItemResponse>>
            .Ok(invites)
            .ToHttpOkWithAuth(context);
    }
}
