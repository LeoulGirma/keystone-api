namespace Keystone.Api.Features.Attachments.ListByTask;

public sealed record AttachmentMetaListItemResponse(Guid AttachmentId, string FileName, string ContentType, long SizeBytes, DateTimeOffset CreatedAt);