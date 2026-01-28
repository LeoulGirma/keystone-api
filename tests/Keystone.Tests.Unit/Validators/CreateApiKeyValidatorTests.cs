using FluentValidation.TestHelper;
using Keystone.Api.Features.ApiKeys.Create;
using Xunit;

namespace Keystone.Tests.Unit.Validators;

public sealed class CreateApiKeyValidatorTests
{
    private readonly CreateApiKeyValidator _validator = new();

    [Fact]
    public void Name_too_short_fails()
    {
        var result = _validator.TestValidate(new CreateApiKeyRequest("aa", null));

        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public void Expires_out_of_range_fails(int days)
    {
        var result = _validator.TestValidate(new CreateApiKeyRequest("valid-name", days));

        result.ShouldHaveValidationErrorFor(x => x.ExpiresInDays);
    }

    [Fact]
    public void Null_expires_is_allowed()
    {
        var result = _validator.TestValidate(new CreateApiKeyRequest("valid-name", null));

        result.ShouldNotHaveValidationErrorFor(x => x.ExpiresInDays);
    }

    [Fact]
    public void Valid_request_passes()
    {
        var result = _validator.TestValidate(new CreateApiKeyRequest("valid-name", 30));

        result.ShouldNotHaveAnyValidationErrors();
    }
}
