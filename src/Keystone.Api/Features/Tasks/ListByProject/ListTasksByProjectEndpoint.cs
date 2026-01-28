using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Tasks.ListByProject;

public static class ListTasksByProjectEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/projects/{projectId:guid}/tasks", Handle);
    }

    private static async Task<Results<Ok<List<TaskListItemResponse>>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid projectId,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var project = await dbContext.Projects
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project is null)
        {
            return Result<List<TaskListItemResponse>>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Project not found.")
                .ToHttpOkWithAuth(context);
        }

        if (!AccessChecks.HasOrgScope(currentUser, project.OrganizationId))
        {
            return Result<List<TaskListItemResponse>>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpOkWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, project.OrganizationId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<List<TaskListItemResponse>>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpOkWithAuth(context);
            }
        }

        var tasks = await dbContext.Tasks
            .Where(t => t.ProjectId == projectId)
            .OrderByIdDescending()
            .Select(MappingExpressions.TaskListItem)
            .ToListAsync(cancellationToken);

        return Result<List<TaskListItemResponse>>
            .Ok(tasks)
            .ToHttpOkWithAuth(context);
    }
}
