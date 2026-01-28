using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Keystone.Core.Entities;
using Microsoft.IdentityModel.Tokens;

namespace Keystone.Api.Infrastructure.Auth.Jwt;

public sealed class JwtTokenService
{
    private readonly JwtSettings _settings;

    public JwtTokenService(AppSettings appSettings)
    {
        _settings = appSettings.Jwt;
    }

    public (string Token, DateTimeOffset ExpiresAt) GenerateAccessToken(User user, string orgRole)
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(_settings.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim("sub", user.Id.ToString()),
            new Claim("userId", user.Id.ToString()),
            new Claim("email", user.Email),
            new Claim("orgRole", orgRole),
            new Claim("auth_type", "Jwt")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: creds);

        var tokenValue = new JwtSecurityTokenHandler().WriteToken(token);
        return (tokenValue, expires);
    }

    public static TokenValidationParameters BuildTokenValidationParameters(IConfiguration configuration)
    {
        var settings = new JwtSettings();
        configuration.GetSection("AppSettings:Jwt").Bind(settings);

        return new TokenValidationParameters
        {
            ValidIssuer = settings.Issuer,
            ValidAudience = settings.Audience,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    }
}
