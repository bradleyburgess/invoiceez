using System.ComponentModel.DataAnnotations;
using Api.DTOs.Account;

namespace Api.Tests;

public class UserChangePasswordRequestDtoValidationTests
{
    private static UserChangePasswordRequestDto ValidDto() => new()
    {
        CurrentPassword = "CurrentPassword1!",
        NewPassword = "NewPassword1!",
        ConfirmNewPassword = "NewPassword1!",
    };

    private static List<ValidationResult> Validate(UserChangePasswordRequestDto dto)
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
        var dto = new UserChangePasswordRequestDto
        {
            CurrentPassword = "",
            NewPassword = "",
            ConfirmNewPassword = "",
        };

        var results = Validate(dto);

        Assert.Equal(3, results.Count);
    }

    [Fact]
    public void ShortNewPassword_IsInvalid()
    {
        var dto = ValidDto();
        dto.NewPassword = "Short1!";
        dto.ConfirmNewPassword = dto.NewPassword;

        var results = Validate(dto);
        Assert.NotEmpty(results);
        Assert.All(results, result => Assert.Contains(nameof(dto.NewPassword), result.MemberNames));
    }

    [Fact]
    public void WeakNewPassword_IsInvalid()
    {
        var dto = ValidDto();
        dto.NewPassword = "alllowercase1!";
        dto.ConfirmNewPassword = dto.NewPassword;

        var result = Assert.Single(Validate(dto));
        Assert.Contains(nameof(dto.NewPassword), result.MemberNames);
    }

    [Fact]
    public void MismatchedConfirmation_IsInvalid()
    {
        var dto = ValidDto();
        dto.ConfirmNewPassword = "DifferentPassword1!";

        var result = Assert.Single(Validate(dto));
        Assert.Contains(nameof(dto.ConfirmNewPassword), result.MemberNames);
    }
}
