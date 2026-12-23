using System.ComponentModel.DataAnnotations;
using Api.DTOs.Auth;

namespace Api.Tests;

public class AuthRequestDtoValidationTests
{
    private static AuthRegisterRequestDto ValidRegistration() => new()
    {
        Email = "new@example.test",
        Password = "StrongPass1!",
        ConfirmPassword = "StrongPass1!",
        FirstName = "New",
        LastName = "User",
    };

    private static List<ValidationResult> Validate(object dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void Registration_WithValidValues_Passes()
    {
        Assert.Empty(Validate(ValidRegistration()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Registration_WithInvalidEmail_Fails(string email)
    {
        var dto = ValidRegistration();
        dto.Email = email;

        Assert.Contains(Validate(dto), result => result.MemberNames.Contains(nameof(dto.Email)));
    }

    [Theory]
    [InlineData("Short1!")]
    [InlineData("alllowercase1!")]
    [InlineData("ALLUPPERCASE1!")]
    [InlineData("NoNumberHere!!")]
    [InlineData("NoSpecial12345")]
    public void Registration_WithWeakPassword_Fails(string password)
    {
        var dto = ValidRegistration();
        dto.Password = password;
        dto.ConfirmPassword = password;

        Assert.Contains(Validate(dto), result => result.MemberNames.Contains(nameof(dto.Password)));
    }

    [Fact]
    public void Registration_WithMismatchedConfirmation_Fails()
    {
        var dto = ValidRegistration();
        dto.ConfirmPassword = "DifferentPass1!";

        Assert.Contains(Validate(dto), result => result.MemberNames.Contains(nameof(dto.ConfirmPassword)));
    }

    [Fact]
    public void Login_WithValidValues_Passes()
    {
        var dto = new AuthLoginRequestDto
        {
            Email = "user@example.test",
            Password = "StrongPass1!",
        };

        Assert.Empty(Validate(dto));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Login_WithInvalidEmail_Fails(string email)
    {
        var dto = new AuthLoginRequestDto { Email = email, Password = "StrongPass1!" };

        Assert.Contains(Validate(dto), result => result.MemberNames.Contains(nameof(dto.Email)));
    }
}
