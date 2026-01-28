namespace Keystone.Api.Infrastructure.Auth.Jwt;

public sealed class JwtSettings
{
    public string Issuer { get; set; } = "Keystone";
    public string Audience { get; set; } = "Keystone";
    public string SigningKey { get; set; } = "dev-signing-key-change-1234567890";
    public int AccessTokenMinutes { get; set; } = 60;
}
