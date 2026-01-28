using FluentValidation;

namespace Keystone.Api.Features.Organizations.Create;

public sealed class CreateOrganizationValidator : AbstractValidator<CreateOrganizationRequest>
{
    public CreateOrganizationValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(3, 100);
    }
}