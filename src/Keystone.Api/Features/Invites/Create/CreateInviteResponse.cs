namespace Keystone.Api.Features.Invites.Create;

public sealed record CreateInviteResponse(Guid InviteId, string Email, DateTimeOffset ExpiresAt);