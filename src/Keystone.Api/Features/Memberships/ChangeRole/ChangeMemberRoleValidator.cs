using FluentValidation;

namespace Keystone.Api.Features.Memberships.ChangeRole;

public sealed class ChangeMemberRoleValidator : AbstractValidator<ChangeMemberRoleRequest>
{
    public ChangeMemberRoleValidator()
    {
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(role => role is "Owner" or "Admin" or "Member")
            .WithMessage("Role must be Owner, Admin, or Member.");
    }
}