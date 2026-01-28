using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using TaskPriority = Keystone.Core.Enums.TaskPriority;
using TaskStatus = Keystone.Core.Enums.TaskStatus;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Tasks.Update;

public static class UpdateTaskEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPatch("/api/tasks/{taskId:guid}", Handle);
    }

    private static async Task<Results<Ok<UpdateTaskResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid taskId,
        UpdateTaskRequest request,
        IValidator<UpdateTaskRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<UpdateTaskResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpOkWithAuth(context);
        }

        var task = await dbContext.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return Result<UpdateTaskResponse>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Task not found.")
                .ToHttpOkWithAuth(context);
        }

        if (!AccessChecks.HasOrgScope(currentUser, task.Project.OrganizationId))
        {
            return Result<UpdateTaskResponse>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpOkWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, task.Project.OrganizationId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<UpdateTaskResponse>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpOkWithAuth(context);
            }
        }

        var updated = false;
        if (request.Title is not null)
        {
            task.Title = request.Title.Trim();
            updated = true;
        }

        if (request.Description is not null)
        {
            task.Description = request.Description.Trim();
            updated = true;
        }

        if (request.Priority.HasValue)
        {
            task.Priority = (TaskPriority)request.Priority.Value;
            updated = true;
        }

        if (request.DueAt.HasValue)
        {
            task.DueAt = request.DueAt;
            updated = true;
        }

        if (request.Status is not null)
        {
            task.Status = Enum.Parse<TaskStatus>(request.Status, true);
            updated = true;
        }

        if (task.Status == TaskStatus.Done)
        {
            var now = DateTimeOffset.UtcNow;
            if (task.DueAt.HasValue && task.DueAt.Value > now)
            {
                return Result<UpdateTaskResponse>
                    .Fail(StatusCodes.Status400BadRequest, "DueAtInFuture", "Completed tasks cannot have a future due date.")
                    .ToHttpOkWithAuth(context);
            }

            task.UpdatedAt = now;
        }
        else if (updated)
        {
            task.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = task.ToUpdateTaskResponse();

        return Result<UpdateTaskResponse>
            .Ok(response)
            .ToHttpOkWithAuth(context);
    }
}
