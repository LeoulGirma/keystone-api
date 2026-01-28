using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Attachments.Create;

public static class CreateAttachmentMetaEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/tasks/{taskId:guid}/attachments", Handle);
    }

    private static async Task<Results<Created<CreateAttachmentMetaResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid taskId,
        CreateAttachmentMetaRequest request,
        IValidator<CreateAttachmentMetaRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<CreateAttachmentMetaResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpCreatedWithAuth(context);
        }

        var task = await dbContext.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return Result<CreateAttachmentMetaResponse>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Task not found.")
                .ToHttpCreatedWithAuth(context);
        }

        if (!AccessChecks.HasOrgScope(currentUser, task.Project.OrganizationId))
        {
            return Result<CreateAttachmentMetaResponse>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpCreatedWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, task.Project.OrganizationId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<CreateAttachmentMetaResponse>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpCreatedWithAuth(context);
            }
        }

        var now = DateTimeOffset.UtcNow;
        var attachment = new AttachmentMeta
        {
            Id = Guid.NewGuid(),
            TaskId = taskId,
            FileName = request.FileName.Trim(),
            ContentType = request.ContentType.Trim(),
            SizeBytes = request.SizeBytes,
            CreatedAt = now
        };

        dbContext.Attachments.Add(attachment);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = attachment.ToCreateAttachmentResponse();

        return Result<CreateAttachmentMetaResponse>
            .Created($"/api/tasks/{taskId}/attachments/{attachment.Id}", response)
            .ToHttpCreatedWithAuth(context);
    }
}
