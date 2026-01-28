using System.Security.Cryptography;
using System.Text;
using Keystone.Api.Data;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Keystone.Api.Infrastructure.Idempotency;

public sealed class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IdempotencyOptions _options;
    private readonly ILogger<IdempotencyMiddleware> _logger;

    public IdempotencyMiddleware(RequestDelegate next, IdempotencyOptions options, ILogger<IdempotencyMiddleware> logger)
    {
        _next = next;
        _options = options;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context, AppDbContext dbContext, CurrentUserAccessor currentUser)
    {
        if (!IsIdempotentRequest(context))
        {
            await _next(context);
            return;
        }

        if (!IdempotencyKeyHelper.TryGetKey(context.Request, _options, out var key))
        {
            await _next(context);
            return;
        }

        var userId = currentUser.ActorId ?? Guid.Empty;
        var compositeKey = IdempotencyKeyHelper.BuildCompositeKey(context.Request.Path, key);
        var requestHash = await ComputeRequestHash(context.Request);

        var existing = await dbContext.IdempotencyRecords
            .FirstOrDefaultAsync(r => r.UserId == userId && r.Key == compositeKey);

        if (existing is not null)
        {
            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            {
                _logger.LogWarning("Idempotency conflict for {Key}", compositeKey);
                var error = ApiErrorResponse.From(context.TraceIdentifier, "IdempotencyKeyReuse", "Idempotency key reuse with different payload.");
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(error);
                return;
            }

            _logger.LogInformation("Idempotency replay for {Key}", compositeKey);
            context.Response.StatusCode = existing.ResponseStatus;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(existing.ResponseBodyJson);
            return;
        }

        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);
        }
        catch
        {
            context.Response.Body = originalBody;
            throw;
        }

        buffer.Position = 0;
        var responseBody = await new StreamReader(buffer).ReadToEndAsync();
        buffer.Position = 0;
        await buffer.CopyToAsync(originalBody);
        context.Response.Body = originalBody;

        var record = new IdempotencyRecord
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Key = compositeKey,
            RequestHash = requestHash,
            ResponseStatus = context.Response.StatusCode,
            ResponseBodyJson = responseBody,
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.IdempotencyRecords.Add(record);
        await dbContext.SaveChangesAsync();
    }

    private static bool IsIdempotentRequest(HttpContext context)
    {
        if (!HttpMethods.IsPost(context.Request.Method))
        {
            return false;
        }

        var endpoint = context.GetEndpoint();
        return endpoint?.Metadata.GetMetadata<IdempotencyMetadata>() is not null;
    }

    private static async Task<string> ComputeRequestHash(HttpRequest request)
    {
        request.EnableBuffering();
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        request.Body.Position = 0;
        var raw = $"{request.Path}|{body}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash);
    }
}
