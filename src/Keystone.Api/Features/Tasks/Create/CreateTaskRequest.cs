namespace Keystone.Api.Features.Tasks.Create;

public sealed record CreateTaskRequest(string Title, string? Description, int Priority, DateTimeOffset? DueAt);