namespace Keystone.Api.Features.Invites.Create;

public sealed record CreateInviteRequest(string Email, int ExpiresInHours);