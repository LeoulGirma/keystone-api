using FluentValidation.TestHelper;
using Keystone.Api.Features.Tasks.Create;
using Xunit;

namespace Keystone.Tests.Unit.Validators;

public sealed class CreateTaskValidatorTests
{
    private readonly CreateTaskValidator _validator = new();

    [Fact]
    public void Title_too_short_fails()
    {
        var result = _validator.TestValidate(new CreateTaskRequest("ab", null, 3, null));

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void Priority_out_of_range_fails()
    {
        var result = _validator.TestValidate(new CreateTaskRequest("Valid title", null, 0, null));

        result.ShouldHaveValidationErrorFor(x => x.Priority);
    }

    [Fact]
    public void Valid_request_passes()
    {
        var result = _validator.TestValidate(new CreateTaskRequest("Valid title", "Desc", 3, null));

        result.ShouldNotHaveAnyValidationErrors();
    }
}
