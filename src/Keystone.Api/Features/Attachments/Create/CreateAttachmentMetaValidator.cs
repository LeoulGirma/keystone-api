using FluentValidation;

namespace Keystone.Api.Features.Attachments.Create;

public sealed class CreateAttachmentMetaValidator : AbstractValidator<CreateAttachmentMetaRequest>
{
    public CreateAttachmentMetaValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().Length(1, 255);
        RuleFor(x => x.SizeBytes).InclusiveBetween(1, 100000000);
    }
}