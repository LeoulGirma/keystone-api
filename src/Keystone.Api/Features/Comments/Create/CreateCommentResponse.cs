namespace Keystone.Api.Features.Comments.Create;

public sealed record CreateCommentResponse(Guid CommentId, Guid TaskId, string Body, DateTimeOffset CreatedAt);