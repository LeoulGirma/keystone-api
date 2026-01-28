using FluentValidation;

namespace Keystone.Api.Features.Labels.Create;

public sealed class CreateLabelValidator : AbstractValidator<CreateLabelRequest>
{
    public CreateLabelValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(2, 50);
    }
}