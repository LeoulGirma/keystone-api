namespace Keystone.Api.Features.Labels.Create;

public sealed record CreateLabelResponse(Guid LabelId, Guid OrgId, string Name, string? Color, DateTimeOffset CreatedAt);