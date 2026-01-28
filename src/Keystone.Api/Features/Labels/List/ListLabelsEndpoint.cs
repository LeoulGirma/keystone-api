using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Labels.List;

public static class ListLabelsEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/orgs/{orgId:guid}/labels", Handle);
    }

    private static async Task<Results<Ok<List<LabelListItemResponse>>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!AccessChecks.HasOrgScope(currentUser, orgId))
        {
            return Result<List<LabelListItemResponse>>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpOkWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, orgId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<List<LabelListItemResponse>>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpOkWithAuth(context);
            }
        }

        var labels = await dbContext.Labels
            .Where(l => l.OrganizationId == orgId)
            .OrderBy(l => l.Name)
            .Select(MappingExpressions.LabelListItem)
            .ToListAsync(cancellationToken);

        return Result<List<LabelListItemResponse>>
            .Ok(labels)
            .ToHttpOkWithAuth(context);
    }
}
