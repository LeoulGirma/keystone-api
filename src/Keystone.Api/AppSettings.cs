using Keystone.Api.Infrastructure.Auth.Jwt;

namespace Keystone.Api;

public sealed class AppSettings
{
    public JwtSettings Jwt { get; set; } = new();
    public OutboxSettings Outbox { get; set; } = new();
    public RateLimitSettings RateLimiting { get; set; } = new();
}

public sealed class OutboxSettings
{
    public int BatchSize { get; set; } = 50;
    public int IntervalSeconds { get; set; } = 5;
}

public sealed class RateLimitSettings
{
    public int AuthPermitLimit { get; set; } = 20;
    public int AuthWindowSeconds { get; set; } = 60;
    public int AuthQueueLimit { get; set; } = 0;
}
