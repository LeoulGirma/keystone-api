namespace Keystone.Api.Features.ApiKeys.List;

public sealed record ApiKeyListItemResponse(Guid ApiKeyId, string Name, string Prefix, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, DateTimeOffset? ExpiresAt);