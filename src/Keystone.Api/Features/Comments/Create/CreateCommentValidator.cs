using FluentValidation;

namespace Keystone.Api.Features.Comments.Create;

public sealed class CreateCommentValidator : AbstractValidator<CreateCommentRequest>
{
    public CreateCommentValidator()
    {
        RuleFor(x => x.Body).NotEmpty().Length(1, 2000);
    }
}