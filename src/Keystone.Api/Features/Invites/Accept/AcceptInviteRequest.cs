namespace Keystone.Api.Features.Invites.Accept;

public sealed record AcceptInviteRequest(string Token, string Password);