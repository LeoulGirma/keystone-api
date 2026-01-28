using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Projects.List;

public static class ListProjectsEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/orgs/{orgId:guid}/projects", Handle);
    }

    private static async Task<Results<Ok<List<ProjectListItemResponse>>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!AccessChecks.HasOrgScope(currentUser, orgId))
        {
            return Result<List<ProjectListItemResponse>>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpOkWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, orgId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<List<ProjectListItemResponse>>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpOkWithAuth(context);
            }
        }

        var projects = await dbContext.Projects
            .Where(p => p.OrganizationId == orgId)
            .OrderByIdDescending()
            .Select(MappingExpressions.ProjectListItem)
            .ToListAsync(cancellationToken);

        return Result<List<ProjectListItemResponse>>
            .Ok(projects)
            .ToHttpOkWithAuth(context);
    }
}
