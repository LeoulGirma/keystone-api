using FluentValidation.TestHelper;
using Keystone.Api.Features.Memberships.ChangeRole;
using Xunit;

namespace Keystone.Tests.Unit.Validators;

public sealed class ChangeMemberRoleValidatorTests
{
    private readonly ChangeMemberRoleValidator _validator = new();

    [Fact]
    public void Empty_role_fails()
    {
        var result = _validator.TestValidate(new ChangeMemberRoleRequest(string.Empty));

        result.ShouldHaveValidationErrorFor(x => x.Role);
    }

    [Fact]
    public void Invalid_role_fails()
    {
        var result = _validator.TestValidate(new ChangeMemberRoleRequest("Guest"));

        result.ShouldHaveValidationErrorFor(x => x.Role);
    }

    [Theory]
    [InlineData("Owner")]
    [InlineData("Admin")]
    [InlineData("Member")]
    public void Valid_roles_pass(string role)
    {
        var result = _validator.TestValidate(new ChangeMemberRoleRequest(role));

        result.ShouldNotHaveValidationErrorFor(x => x.Role);
    }
}
