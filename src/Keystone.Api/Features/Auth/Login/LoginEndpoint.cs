using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Auth.Jwt;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Results;
using Keystone.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Auth.Login;

public static class LoginEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", Handle)
            .AllowAnonymous()
            .RequireRateLimiting("AuthLimiter");
    }

    private static async Task<Results<Ok<LoginResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>>> Handle(
        LoginRequest request,
        IValidator<LoginRequest> validator,
        AppDbContext dbContext,
        JwtTokenService tokenService,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<LoginResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpOk(context);
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            var errors = new Dictionary<string, string[]>
            {
                ["Password"] = new[] { "Invalid credentials." }
            };

            return Result<LoginResponse>
                .Fail(StatusCodes.Status400BadRequest, "InvalidCredentials", "Invalid credentials.", errors)
                .ToHttpOk(context);
        }

        var roles = await dbContext.Memberships
            .Where(m => m.UserId == user.Id)
            .Select(m => m.Role)
            .ToListAsync(cancellationToken);

        var role = roles.Contains(OrgRole.Owner)
            ? "Owner"
            : roles.Contains(OrgRole.Admin)
                ? "Admin"
                : "Member";

        var (token, expiresAt) = tokenService.GenerateAccessToken(user, role);
        var expiresIn = (int)Math.Max(0, (expiresAt - DateTimeOffset.UtcNow).TotalSeconds);

        var response = new LoginResponse(token, "Bearer", expiresIn);
        return Result<LoginResponse>
            .Ok(response)
            .ToHttpOk(context);
    }
}
