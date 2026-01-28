using System.Security.Cryptography;
using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Auth.ApiKey;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Idempotency;
using Keystone.Api.Infrastructure.Results;
using Keystone.Api.Infrastructure.Telemetry;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.ApiKeys.Create;

public static class CreateApiKeyEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orgs/{orgId:guid}/apikeys", Handle)
            .RequireAuthorization("UserOnly")
            .RequireAuthorization("OrgAdminOrOwner")
            .WithMetadata(new IdempotencyMetadata());
    }

    private static async Task<Results<Created<CreateApiKeyResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        CreateApiKeyRequest request,
        IValidator<CreateApiKeyRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var actorId = currentUser.UserId;
        if (actorId is null)
        {
            return Result<CreateApiKeyResponse>
                .Fail(StatusCodes.Status401Unauthorized, "Unauthorized", "Authentication required.")
                .ToHttpCreatedWithAuth(context);
        }

        var isAdmin = await AccessChecks.IsOrgAdminOrOwnerAsync(dbContext, orgId, actorId.Value, cancellationToken);
        if (!isAdmin)
        {
            return Result<CreateApiKeyResponse>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpCreatedWithAuth(context);
        }

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<CreateApiKeyResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpCreatedWithAuth(context);
        }

        var orgExists = await dbContext.Organizations.AnyAsync(o => o.Id == orgId, cancellationToken);
        if (!orgExists)
        {
            return Result<CreateApiKeyResponse>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Organization not found.")
                .ToHttpCreatedWithAuth(context);
        }

        var rawKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var prefix = rawKey.Substring(0, 6);
        var hashed = ApiKeyHasher.Hash(rawKey);

        var now = DateTimeOffset.UtcNow;
        var apiKey = new ApiKey
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Name = request.Name.Trim(),
            KeyHash = hashed,
            Prefix = prefix,
            ExpiresAt = request.ExpiresInDays.HasValue ? now.AddDays(request.ExpiresInDays.Value) : null,
            CreatedAt = now
        };

        dbContext.ApiKeys.Add(apiKey);
        await dbContext.SaveChangesAsync(cancellationToken);

        KeystoneMetrics.ApiKeysCreated.Add(1);

        var response = apiKey.ToCreateApiKeyResponse(rawKey);
        return Result<CreateApiKeyResponse>
            .Created($"/api/apikeys/{apiKey.Id}", response)
            .ToHttpCreatedWithAuth(context);
    }
}
