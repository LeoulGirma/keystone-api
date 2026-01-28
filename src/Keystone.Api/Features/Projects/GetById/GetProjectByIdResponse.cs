namespace Keystone.Api.Features.Projects.GetById;

public sealed record GetProjectByIdResponse(Guid ProjectId, Guid OrgId, string Name, string? Description, DateTimeOffset CreatedAt);