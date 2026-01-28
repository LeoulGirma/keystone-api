using FluentValidation;

namespace Keystone.Api.Features.Tasks.Create;

public sealed class CreateTaskValidator : AbstractValidator<CreateTaskRequest>
{
    public CreateTaskValidator()
    {
        RuleFor(x => x.Title).NotEmpty().Length(3, 200);
        RuleFor(x => x.Priority).InclusiveBetween(1, 5);
    }
}