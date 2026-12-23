using System.ComponentModel.DataAnnotations;
using Api.DTOs.Account;

namespace Api.Tests;

public class UserEditDtoValidationTests
{
    private static UserEditDto ValidDto() => new()
    {
        FirstName = "Test",
        LastName = "User",
        Email = "user@example.test",
    };

    private static List<ValidationResult> Validate(UserEditDto dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void ValidDto_PassesValidation()
    {
        Assert.Empty(Validate(ValidDto()));
    }

    [Fact]
    public void EmptyRequiredFields_AreInvalid()
    {
        var dto = new UserEditDto
        {
            FirstName = "",
            LastName = "",
            Email = "",
        };

        var results = Validate(dto);

        Assert.Equal(3, results.Count);
    }

    [Fact]
    public void InvalidEmail_IsInvalid()
    {
        var dto = ValidDto();
        dto.Email = "not-an-email";

        var result = Assert.Single(Validate(dto));
        Assert.Contains(nameof(dto.Email), result.MemberNames);
    }
}
