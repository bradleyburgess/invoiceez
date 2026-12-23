using System.ComponentModel.DataAnnotations;
using Api.DTOs.Business;

namespace Api.Tests;

public class BusinessEditDtoValidationTests
{
    private static BusinessEditDto ValidDto() => new()
    {
        Name = "Business",
        Address = "1 Main Road",
        Email = "business@example.test",
        Phone = "555-0101",
    };

    private static List<ValidationResult> Validate(BusinessEditDto dto)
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
    public void InvalidEmail_IsInvalid()
    {
        var dto = ValidDto();
        dto.Email = "not-an-email";

        var result = Assert.Single(Validate(dto));
        Assert.Equal("Invalid email address format.", result.ErrorMessage);
    }
}
