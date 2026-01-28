using FluentValidation;

namespace Keystone.Api.Features.Tasks.Update;

public sealed class UpdateTaskValidator : AbstractValidator<UpdateTaskRequest>
{
    public UpdateTaskValidator()
    {
        RuleFor(x => x.Title)
            .Length(3, 200)
            .When(x => x.Title is not null);

        RuleFor(x => x.Priority)
            .InclusiveBetween(1, 5)
            .When(x => x.Priority.HasValue);

        RuleFor(x => x.Status)
            .Must(status => status is "Backlog" or "InProgress" or "Done")
            .When(x => x.Status is not null)
            .WithMessage("Status must be Backlog, InProgress, or Done.");
    }
}