namespace Keystone.Api.Features.Tasks.Create;

public sealed record CreateTaskResponse(Guid TaskId, Guid ProjectId, string Title, string? Description, string Status, int Priority, DateTimeOffset? DueAt, DateTimeOffset CreatedAt);