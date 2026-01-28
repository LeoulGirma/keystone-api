namespace Keystone.Api.Features.ApiKeys.Create;

public sealed record CreateApiKeyResponse(Guid ApiKeyId, string Prefix, string PlainTextKey, DateTimeOffset? ExpiresAt);