namespace Keystone.Api.Features.Tasks.Update;

public sealed record UpdateTaskRequest(string? Title, string? Description, string? Status, int? Priority, DateTimeOffset? DueAt);