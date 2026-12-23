using System.ComponentModel.DataAnnotations;
using Api.DTOs.Customer;

namespace Api.Tests;

public class CustomerEditDtoValidationTests
{
    private static CustomerEditDto ValidDto() => new()
    {
        Name = "Alice Customer",
        Email = "alice@example.test",
        Phone = "555-0201",
        Address = "10 Customer Lane",
    };

    private static List<ValidationResult> Validate(CustomerEditDto dto)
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
        var dto = new CustomerEditDto
        {
            Name = "",
            Email = "",
            Phone = "",
            Address = "",
        };

        var results = Validate(dto);

        Assert.Equal(4, results.Count);
    }

    [Fact]
    public void InvalidEmail_IsInvalid()
    {
        var dto = ValidDto();
        dto.Email = "not-an-email";

        var result = Assert.Single(Validate(dto));
        Assert.Equal("Invalid email address format.", result.ErrorMessage);
    }

    [Fact]
    public void NameLongerThan128Characters_IsInvalid()
    {
        var dto = ValidDto();
        dto.Name = new string('a', 129);

        Assert.Contains(Validate(dto), result => result.MemberNames.Contains(nameof(dto.Name)));
    }

    [Fact]
    public void EmailLongerThan128Characters_IsInvalid()
    {
        var dto = ValidDto();
        dto.Email = $"{new string('a', 118)}@example.test";

        Assert.Contains(Validate(dto), result => result.MemberNames.Contains(nameof(dto.Email)));
    }

    [Fact]
    public void PhoneLongerThan32Characters_IsInvalid()
    {
        var dto = ValidDto();
        dto.Phone = new string('1', 33);

        Assert.Contains(Validate(dto), result => result.MemberNames.Contains(nameof(dto.Phone)));
    }

    [Fact]
    public void AddressLongerThan512Characters_IsInvalid()
    {
        var dto = ValidDto();
        dto.Address = new string('a', 513);

        Assert.Contains(Validate(dto), result => result.MemberNames.Contains(nameof(dto.Address)));
    }
}
