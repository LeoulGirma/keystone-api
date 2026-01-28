namespace Keystone.Api.Features.ApiKeys.Create;

public sealed record CreateApiKeyRequest(string Name, int? ExpiresInDays);