using FluentValidation;

namespace Keystone.Api.Features.Projects.Create;

public sealed class CreateProjectValidator : AbstractValidator<CreateProjectRequest>
{
    public CreateProjectValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(3, 100);
    }
}