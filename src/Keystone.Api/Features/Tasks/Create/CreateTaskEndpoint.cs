using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Idempotency;
using Keystone.Api.Infrastructure.Results;
using Keystone.Core.Entities;
using TaskPriority = Keystone.Core.Enums.TaskPriority;
using TaskStatus = Keystone.Core.Enums.TaskStatus;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Tasks.Create;

public static class CreateTaskEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/projects/{projectId:guid}/tasks", Handle)
            .WithMetadata(new IdempotencyMetadata());
    }

    private static async Task<Results<Created<CreateTaskResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid projectId,
        CreateTaskRequest request,
        IValidator<CreateTaskRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<CreateTaskResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpCreatedWithAuth(context);
        }

        var project = await dbContext.Projects
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project is null)
        {
            return Result<CreateTaskResponse>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Project not found.")
                .ToHttpCreatedWithAuth(context);
        }

        if (!AccessChecks.HasOrgScope(currentUser, project.OrganizationId))
        {
            return Result<CreateTaskResponse>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpCreatedWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, project.OrganizationId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<CreateTaskResponse>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpCreatedWithAuth(context);
            }
        }

        var now = DateTimeOffset.UtcNow;
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Status = TaskStatus.Backlog,
            Priority = (TaskPriority)request.Priority,
            DueAt = request.DueAt,
            CreatedAt = now
        };

        dbContext.Tasks.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = task.ToCreateTaskResponse();
        return Result<CreateTaskResponse>
            .Created($"/api/tasks/{task.Id}", response)
            .ToHttpCreatedWithAuth(context);
    }
}
