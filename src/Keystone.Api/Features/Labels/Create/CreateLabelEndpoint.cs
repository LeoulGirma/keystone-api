using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Idempotency;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Labels.Create;

public static class CreateLabelEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orgs/{orgId:guid}/labels", Handle)
            .WithMetadata(new IdempotencyMetadata());
    }

    private static async Task<Results<Created<CreateLabelResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        CreateLabelRequest request,
        IValidator<CreateLabelRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!AccessChecks.HasOrgScope(currentUser, orgId))
        {
            return Result<CreateLabelResponse>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpCreatedWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, orgId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<CreateLabelResponse>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpCreatedWithAuth(context);
            }
        }

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<CreateLabelResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpCreatedWithAuth(context);
        }

        var orgExists = await dbContext.Organizations.AnyAsync(o => o.Id == orgId, cancellationToken);
        if (!orgExists)
        {
            return Result<CreateLabelResponse>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Organization not found.")
                .ToHttpCreatedWithAuth(context);
        }

        var now = DateTimeOffset.UtcNow;
        var label = new Label
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Name = request.Name.Trim(),
            Color = request.Color?.Trim(),
            CreatedAt = now
        };

        dbContext.Labels.Add(label);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = label.ToCreateLabelResponse();
        return Result<CreateLabelResponse>
            .Created($"/api/orgs/{orgId}/labels/{label.Id}", response)
            .ToHttpCreatedWithAuth(context);
    }
}
