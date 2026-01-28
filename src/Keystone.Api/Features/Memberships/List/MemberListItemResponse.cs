namespace Keystone.Api.Features.Memberships.List;

public sealed record MemberListItemResponse(Guid UserId, string Email, string Role, DateTimeOffset JoinedAt);