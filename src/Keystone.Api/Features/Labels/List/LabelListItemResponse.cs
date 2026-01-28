namespace Keystone.Api.Features.Labels.List;

public sealed record LabelListItemResponse(Guid LabelId, string Name, string? Color, DateTimeOffset CreatedAt);