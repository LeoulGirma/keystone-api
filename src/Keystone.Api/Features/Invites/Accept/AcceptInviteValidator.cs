using FluentValidation;

namespace Keystone.Api.Features.Invites.Accept;

public sealed class AcceptInviteValidator : AbstractValidator<AcceptInviteRequest>
{
    public AcceptInviteValidator()
    {
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
    }
}