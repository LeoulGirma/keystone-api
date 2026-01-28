using FluentValidation.TestHelper;
using Keystone.Api.Features.Tasks.Update;
using Xunit;

namespace Keystone.Tests.Unit.Validators;

public sealed class UpdateTaskValidatorTests
{
    private readonly UpdateTaskValidator _validator = new();

    [Fact]
    public void Invalid_status_fails()
    {
        var result = _validator.TestValidate(new UpdateTaskRequest(null, null, "Bad", null, null));

        result.ShouldHaveValidationErrorFor(x => x.Status);
    }

    [Fact]
    public void Priority_out_of_range_fails()
    {
        var result = _validator.TestValidate(new UpdateTaskRequest(null, null, null, 6, null));

        result.ShouldHaveValidationErrorFor(x => x.Priority);
    }

    [Fact]
    public void Null_fields_are_allowed()
    {
        var result = _validator.TestValidate(new UpdateTaskRequest(null, null, null, null, null));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Valid_status_passes()
    {
        var result = _validator.TestValidate(new UpdateTaskRequest(null, null, "Done", null, null));

        result.ShouldNotHaveValidationErrorFor(x => x.Status);
    }
}
