namespace Keystone.Api.Features.Attachments.Create;

public sealed record CreateAttachmentMetaResponse(Guid AttachmentId, Guid TaskId, string FileName, string ContentType, long SizeBytes, DateTimeOffset CreatedAt);