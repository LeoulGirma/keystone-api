namespace Keystone.Api.Infrastructure.Idempotency;

public sealed class IdempotencyOptions
{
    public string HeaderName { get; set; } = "IdempotencyKey";
}