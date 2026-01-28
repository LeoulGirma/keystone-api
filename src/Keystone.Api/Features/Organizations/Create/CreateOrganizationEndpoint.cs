using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Idempotency;
using Keystone.Api.Infrastructure.Results;
using Keystone.Core.Entities;
using Keystone.Core.Enums;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Organizations.Create;

public static class CreateOrganizationEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orgs", Handle)
            .RequireAuthorization("UserOnly")
            .WithMetadata(new IdempotencyMetadata());
    }

    private static async Task<Results<Created<CreateOrganizationResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        CreateOrganizationRequest request,
        IValidator<CreateOrganizationRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (userId is null)
        {
            return Result<CreateOrganizationResponse>
                .Fail(StatusCodes.Status401Unauthorized, "Unauthorized", "Authentication required.")
                .ToHttpCreatedWithAuth(context);
        }

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<CreateOrganizationResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpCreatedWithAuth(context);
        }

        var now = DateTimeOffset.UtcNow;
        var org = new Organization
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            CreatedAt = now
        };

        var membership = new Membership
        {
            Id = Guid.NewGuid(),
            OrganizationId = org.Id,
            UserId = userId.Value,
            Role = OrgRole.Owner,
            CreatedAt = now
        };

        dbContext.Organizations.Add(org);
        dbContext.Memberships.Add(membership);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = org.ToCreateOrganizationResponse();
        return Result<CreateOrganizationResponse>
            .Created($"/api/orgs/{org.Id}", response)
            .ToHttpCreatedWithAuth(context);
    }
}
