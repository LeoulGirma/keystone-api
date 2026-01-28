using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Projects.Delete;

public static class DeleteProjectEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/projects/{projectId:guid}", Handle)
            .RequireAuthorization("OrgAdminOrOwner");
    }

    private static async Task<Results<NoContent, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid projectId,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var project = await dbContext.Projects.FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);
        if (project is null)
        {
            return Result<bool>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Project not found.")
                .ToHttpNoContentWithAuth(context);
        }

        if (!AccessChecks.HasOrgScope(currentUser, project.OrganizationId))
        {
            return Result<bool>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpNoContentWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var isAdmin = await AccessChecks.IsOrgAdminOrOwnerAsync(dbContext, project.OrganizationId, userId.Value, cancellationToken);
            if (!isAdmin)
            {
                return Result<bool>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpNoContentWithAuth(context);
            }
        }

        project.IsDeleted = true;
        project.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>
            .Ok(true)
            .ToHttpNoContentWithAuth(context);
    }
}
