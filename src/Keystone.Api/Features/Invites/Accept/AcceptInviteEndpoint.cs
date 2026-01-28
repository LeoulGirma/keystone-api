using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Idempotency;
using Keystone.Api.Infrastructure.Results;
using Keystone.Api.Infrastructure.Security;
using Keystone.Api.Infrastructure.Telemetry;
using Keystone.Core.Entities;
using Keystone.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Invites.Accept;

public static class AcceptInviteEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/invites/accept", Handle)
            .AllowAnonymous()
            .WithMetadata(new IdempotencyMetadata());
    }

    private static async Task<Results<Ok<AcceptInviteResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        AcceptInviteRequest request,
        IValidator<AcceptInviteRequest> validator,
        AppDbContext dbContext,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<AcceptInviteResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpOkWithExtendedErrors(context);
        }

        var tokenHash = TokenHasher.Hash(request.Token.Trim());
        var invite = await dbContext.Invites.FirstOrDefaultAsync(i => i.TokenHash == tokenHash, cancellationToken);
        if (invite is null)
        {
            return Result<AcceptInviteResponse>
                .Fail(StatusCodes.Status404NotFound, "InvalidInviteToken", "Invite token is invalid.")
                .ToHttpOkWithExtendedErrors(context);
        }

        if (invite.AcceptedAt is not null)
        {
            return Result<AcceptInviteResponse>
                .Fail(StatusCodes.Status409Conflict, "InviteAlreadyAccepted", "Invite already accepted.")
                .ToHttpOkWithExtendedErrors(context);
        }

        var now = DateTimeOffset.UtcNow;
        if (invite.ExpiresAt <= now)
        {
            return Result<AcceptInviteResponse>
                .Fail(StatusCodes.Status410Gone, "InviteExpired", "Invite has expired.")
                .ToHttpOkWithExtendedErrors(context);
        }

        var email = invite.Email.Trim().ToLowerInvariant();
        var existingUser = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (existingUser is not null)
        {
            return Result<AcceptInviteResponse>
                .Fail(StatusCodes.Status409Conflict, "UserExists", "User already exists.")
                .ToHttpOkWithExtendedErrors(context);
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = PasswordHasher.Hash(request.Password),
            CreatedAt = now
        };

        var membership = new Membership
        {
            Id = Guid.NewGuid(),
            OrganizationId = invite.OrganizationId,
            UserId = user.Id,
            Role = OrgRole.Member,
            CreatedAt = now
        };

        invite.AcceptedAt = now;

        dbContext.Users.Add(user);
        dbContext.Memberships.Add(membership);
        await dbContext.SaveChangesAsync(cancellationToken);

        KeystoneMetrics.InvitesAccepted.Add(1);

        var response = new AcceptInviteResponse(user.Id, invite.OrganizationId);
        return Result<AcceptInviteResponse>
            .Ok(response)
            .ToHttpOkWithExtendedErrors(context);
    }
}
