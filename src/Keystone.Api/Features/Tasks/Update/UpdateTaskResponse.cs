namespace Keystone.Api.Features.Tasks.Update;

public sealed record UpdateTaskResponse(Guid TaskId, Guid ProjectId, string Title, string? Description, string Status, int Priority, DateTimeOffset? DueAt, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);