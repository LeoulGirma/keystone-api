namespace Keystone.Api.Features.Tasks.ListByProject;

public sealed record TaskListItemResponse(Guid TaskId, string Title, string Status, int Priority, DateTimeOffset? DueAt, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);