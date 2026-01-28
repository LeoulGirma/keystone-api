namespace Keystone.Api.Features.Invites.List;

public sealed record InviteListItemResponse(Guid InviteId, string Email, DateTimeOffset ExpiresAt, DateTimeOffset? AcceptedAt);