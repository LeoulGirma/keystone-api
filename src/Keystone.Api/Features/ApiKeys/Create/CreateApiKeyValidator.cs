using FluentValidation;

namespace Keystone.Api.Features.ApiKeys.Create;

public sealed class CreateApiKeyValidator : AbstractValidator<CreateApiKeyRequest>
{
    public CreateApiKeyValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(3, 100);
        RuleFor(x => x.ExpiresInDays)
            .InclusiveBetween(1, 365)
            .When(x => x.ExpiresInDays.HasValue);
    }
}