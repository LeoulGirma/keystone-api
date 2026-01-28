using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Labels.Assign;

public static class AssignLabelEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/tasks/{taskId:guid}/labels", Handle);
    }

    private static async Task<Results<NoContent, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid taskId,
        AssignLabelRequest request,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var task = await dbContext.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return Result<bool>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Task not found.")
                .ToHttpNoContentWithAuth(context);
        }

        if (!AccessChecks.HasOrgScope(currentUser, task.Project.OrganizationId))
        {
            return Result<bool>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpNoContentWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, task.Project.OrganizationId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<bool>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpNoContentWithAuth(context);
            }
        }

        var label = await dbContext.Labels.FirstOrDefaultAsync(l => l.Id == request.LabelId, cancellationToken);
        if (label is null)
        {
            return Result<bool>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Label not found.")
                .ToHttpNoContentWithAuth(context);
        }

        if (label.OrganizationId != task.Project.OrganizationId)
        {
            return Result<bool>
                .Fail(StatusCodes.Status409Conflict, "LabelOrgMismatch", "Label does not belong to the task organization.")
                .ToHttpNoContentWithAuth(context);
        }

        var exists = await dbContext.TaskLabels
            .AnyAsync(tl => tl.TaskId == task.Id && tl.LabelId == label.Id, cancellationToken);

        if (!exists)
        {
            dbContext.TaskLabels.Add(new TaskLabel { TaskId = task.Id, LabelId = label.Id });
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result<bool>
            .Ok(true)
            .ToHttpNoContentWithAuth(context);
    }
}
