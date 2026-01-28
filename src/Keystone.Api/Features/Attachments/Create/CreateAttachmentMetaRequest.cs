namespace Keystone.Api.Features.Attachments.Create;

public sealed record CreateAttachmentMetaRequest(string FileName, string ContentType, long SizeBytes);