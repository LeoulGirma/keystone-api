namespace Keystone.Api.Features.Projects.List;

public sealed record ProjectListItemResponse(Guid ProjectId, string Name, string? Description, DateTimeOffset CreatedAt);