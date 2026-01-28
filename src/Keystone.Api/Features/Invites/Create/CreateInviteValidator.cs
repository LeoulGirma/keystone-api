using FluentValidation;

namespace Keystone.Api.Features.Invites.Create;

public sealed class CreateInviteValidator : AbstractValidator<CreateInviteRequest>
{
    public CreateInviteValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.ExpiresInHours).InclusiveBetween(1, 168);
    }
}