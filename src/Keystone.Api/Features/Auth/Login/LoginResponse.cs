namespace Keystone.Api.Features.Auth.Login;

public sealed record LoginResponse(string AccessToken, string TokenType, int ExpiresInSeconds);