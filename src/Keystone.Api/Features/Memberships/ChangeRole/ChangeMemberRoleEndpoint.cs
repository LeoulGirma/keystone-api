using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Memberships.ChangeRole;

public static class ChangeMemberRoleEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPatch("/api/orgs/{orgId:guid}/members/{userId:guid}/role", Handle)
            .RequireAuthorization("OrgAdminOrOwner");
    }

    private static async Task<Results<NoContent, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        Guid userId,
        ChangeMemberRoleRequest request,
        IValidator<ChangeMemberRoleRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!AccessChecks.HasOrgScope(currentUser, orgId))
        {
            return Result<bool>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpNoContentWithAuth(context);
        }

        var actorId = currentUser.UserId;
        if (actorId is not null)
        {
            var isAdmin = await AccessChecks.IsOrgAdminOrOwnerAsync(dbContext, orgId, actorId.Value, cancellationToken);
            if (!isAdmin)
            {
                return Result<bool>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpNoContentWithAuth(context);
            }
        }

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<bool>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpNoContentWithAuth(context);
        }

        var membership = await dbContext.Memberships
            .FirstOrDefaultAsync(m => m.OrganizationId == orgId && m.UserId == userId, cancellationToken);

        if (membership is null)
        {
            return Result<bool>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Membership not found.")
                .ToHttpNoContentWithAuth(context);
        }

        var newRole = Enum.Parse<OrgRole>(request.Role, true);
        if (membership.Role == OrgRole.Owner && newRole != OrgRole.Owner)
        {
            var ownerCount = await dbContext.Memberships
                .CountAsync(m => m.OrganizationId == orgId && m.Role == OrgRole.Owner, cancellationToken);

            if (ownerCount <= 1)
            {
                return Result<bool>
                    .Fail(StatusCodes.Status409Conflict, "LastOwnerConstraint", "Cannot remove the last owner.")
                    .ToHttpNoContentWithAuth(context);
            }
        }

        membership.Role = newRole;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result<bool>
            .Ok(true)
            .ToHttpNoContentWithAuth(context);
    }
}
