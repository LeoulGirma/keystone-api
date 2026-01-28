namespace Keystone.Api.Features.Projects.Create;

public sealed record CreateProjectResponse(Guid ProjectId, Guid OrgId, string Name, string? Description, DateTimeOffset CreatedAt);