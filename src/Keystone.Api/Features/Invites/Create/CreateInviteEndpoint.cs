using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Idempotency;
using Keystone.Api.Infrastructure.Results;
using Keystone.Api.Infrastructure.Security;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Invites.Create;

public static class CreateInviteEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orgs/{orgId:guid}/invites", Handle)
            .RequireAuthorization("OrgAdminOrOwner")
            .WithMetadata(new IdempotencyMetadata());
    }

    private static async Task<Results<Created<CreateInviteResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        CreateInviteRequest request,
        IValidator<CreateInviteRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!AccessChecks.HasOrgScope(currentUser, orgId))
        {
            return Result<CreateInviteResponse>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpCreatedWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var isAdmin = await AccessChecks.IsOrgAdminOrOwnerAsync(dbContext, orgId, userId.Value, cancellationToken);
            if (!isAdmin)
            {
                return Result<CreateInviteResponse>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpCreatedWithAuth(context);
            }
        }

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<CreateInviteResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpCreatedWithAuth(context);
        }

        var orgExists = await dbContext.Organizations.AnyAsync(o => o.Id == orgId, cancellationToken);
        if (!orgExists)
        {
            return Result<CreateInviteResponse>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Organization not found.")
                .ToHttpCreatedWithAuth(context);
        }

        var now = DateTimeOffset.UtcNow;
        var invite = new Invite
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Email = request.Email.Trim().ToLowerInvariant(),
            ExpiresAt = now.AddHours(request.ExpiresInHours),
            CreatedAt = now
        };

        var token = invite.Id.ToString("N");
        invite.TokenHash = TokenHasher.Hash(token);

        dbContext.Invites.Add(invite);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = invite.ToCreateInviteResponse();
        return Result<CreateInviteResponse>
            .Created($"/api/orgs/{orgId}/invites/{invite.Id}", response)
            .ToHttpCreatedWithAuth(context);
    }
}
