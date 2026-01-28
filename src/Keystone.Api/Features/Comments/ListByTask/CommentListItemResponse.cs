namespace Keystone.Api.Features.Comments.ListByTask;

public sealed record CommentListItemResponse(Guid CommentId, string Body, DateTimeOffset CreatedAt, Guid AuthorUserId);