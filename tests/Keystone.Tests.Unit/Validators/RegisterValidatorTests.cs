using FluentValidation.TestHelper;
using Keystone.Api.Features.Auth.Register;
using Xunit;

namespace Keystone.Tests.Unit.Validators;

public sealed class RegisterValidatorTests
{
    private readonly RegisterValidator _validator = new();

    [Fact]
    public void Invalid_email_fails()
    {
        var result = _validator.TestValidate(new RegisterRequest("bad-email", "password123"));

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void Short_password_fails()
    {
        var result = _validator.TestValidate(new RegisterRequest("user@example.com", "short"));

        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Fact]
    public void Valid_request_passes()
    {
        var result = _validator.TestValidate(new RegisterRequest("user@example.com", "password123"));

        result.ShouldNotHaveAnyValidationErrors();
    }
}
