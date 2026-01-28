using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Comments.Create;

public static class CreateCommentEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/tasks/{taskId:guid}/comments", Handle)
            .RequireAuthorization("UserOnly");
    }

    private static async Task<Results<Created<CreateCommentResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid taskId,
        CreateCommentRequest request,
        IValidator<CreateCommentRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<CreateCommentResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpCreatedWithAuth(context);
        }

        var task = await dbContext.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return Result<CreateCommentResponse>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Task not found.")
                .ToHttpCreatedWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is null)
        {
            return Result<CreateCommentResponse>
                .Fail(StatusCodes.Status401Unauthorized, "Unauthorized", "Authentication required.")
                .ToHttpCreatedWithAuth(context);
        }

        var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, task.Project.OrganizationId, userId.Value, cancellationToken);
        if (!hasMembership)
        {
            return Result<CreateCommentResponse>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpCreatedWithAuth(context);
        }

        var now = DateTimeOffset.UtcNow;
        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            TaskId = taskId,
            AuthorUserId = userId.Value,
            Body = request.Body.Trim(),
            CreatedAt = now
        };

        dbContext.Comments.Add(comment);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = comment.ToCreateCommentResponse();
        return Result<CreateCommentResponse>
            .Created($"/api/tasks/{taskId}/comments/{comment.Id}", response)
            .ToHttpCreatedWithAuth(context);
    }
}
