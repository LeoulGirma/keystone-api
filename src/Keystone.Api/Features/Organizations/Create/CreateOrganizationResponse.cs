namespace Keystone.Api.Features.Organizations.Create;

public sealed record CreateOrganizationResponse(Guid OrgId, string Name, DateTimeOffset CreatedAt);