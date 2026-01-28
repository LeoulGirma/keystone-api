using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Results;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Auth.Register;

public static class RegisterEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/register", Handle)
            .AllowAnonymous()
            .RequireRateLimiting("AuthLimiter");
    }

    private static async Task<Results<Created<RegisterResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>>> Handle(
        RegisterRequest request,
        IValidator<RegisterRequest> validator,
        AppDbContext dbContext,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<RegisterResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpCreated(context);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var exists = await dbContext.Users.AnyAsync(u => u.Email == email, cancellationToken);
        if (exists)
        {
            return Result<RegisterResponse>
                .Fail(StatusCodes.Status409Conflict, "EmailInUse", "Email already registered.")
                .ToHttpCreated(context);
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = PasswordHasher.Hash(request.Password),
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new RegisterResponse(user.Id, user.Email);
        return Result<RegisterResponse>
            .Created($"/api/users/{user.Id}", response)
            .ToHttpCreated(context);
    }
}
