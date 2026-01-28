using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Comments.ListByTask;

public static class ListCommentsByTaskEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/tasks/{taskId:guid}/comments", Handle);
    }

    private static async Task<Results<Ok<List<CommentListItemResponse>>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid taskId,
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
            return Result<List<CommentListItemResponse>>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Task not found.")
                .ToHttpOkWithAuth(context);
        }

        if (!AccessChecks.HasOrgScope(currentUser, task.Project.OrganizationId))
        {
            return Result<List<CommentListItemResponse>>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpOkWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, task.Project.OrganizationId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<List<CommentListItemResponse>>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpOkWithAuth(context);
            }
        }

        var comments = await dbContext.Comments
            .Where(c => c.TaskId == taskId)
            .OrderById()
            .Select(MappingExpressions.CommentListItem)
            .ToListAsync(cancellationToken);

        return Result<List<CommentListItemResponse>>
            .Ok(comments)
            .ToHttpOkWithAuth(context);
    }
}
