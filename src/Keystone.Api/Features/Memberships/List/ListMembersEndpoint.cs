using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Memberships.List;

public static class ListMembersEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/orgs/{orgId:guid}/members", Handle)
            .RequireAuthorization("OrgAdminOrOwner");
    }

    private static async Task<Results<Ok<List<MemberListItemResponse>>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!AccessChecks.HasOrgScope(currentUser, orgId))
        {
            return Result<List<MemberListItemResponse>>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpOkWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var isAdmin = await AccessChecks.IsOrgAdminOrOwnerAsync(dbContext, orgId, userId.Value, cancellationToken);
            if (!isAdmin)
            {
                return Result<List<MemberListItemResponse>>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpOkWithAuth(context);
            }
        }

        var members = await dbContext.Memberships
            .Where(m => m.OrganizationId == orgId)
            .OrderByIdDescending()
            .Select(MappingExpressions.MemberListItem)
            .ToListAsync(cancellationToken);

        return Result<List<MemberListItemResponse>>
            .Ok(members)
            .ToHttpOkWithAuth(context);
    }
}
