namespace Keystone.Api.Features.Organizations.List;

public sealed record OrganizationListItemResponse(Guid OrgId, string Name, DateTimeOffset CreatedAt);