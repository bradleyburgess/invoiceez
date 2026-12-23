using Api.DTOs.Business;
using Api.DTOs.Customer;
using Api.DTOs.Invoice;
using Logic.Models;

namespace Api.Tests.Support;

public static class TestData
{
    public static User CreateUser(
        Guid id,
        string email = "user@example.test",
        string firstName = "Test",
        string lastName = "User"
    ) => new()
    {
        Id = id,
        UserName = email,
        NormalizedUserName = email.ToUpperInvariant(),
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        FirstName = firstName,
        LastName = lastName,
    };

    public static Business CreateBusiness(
        Guid userId,
        string name = "Acme Studio",
        CurrencyCode defaultCurrency = CurrencyCode.USD
    ) => new()
    {
        Name = name,
        Tagline = "Design and development",
        Address = "1 Main Road",
        Email = "hello@acme.test",
        Phone = "555-0101",
        Website = "https://acme.test",
        DefaultCurrency = defaultCurrency,
        DefaultPaymentInstructions = "Pay within 30 days.",
        UserId = userId,
    };

    public static Customer CreateCustomer(
        Guid userId,
        string name = "Jane Customer",
        string email = "jane@example.test"
    ) => new()
    {
        Name = name,
        Email = email,
        Phone = "555-0201",
        Address = "10 Customer Lane",
        UserId = userId,
    };

    public static Invoice CreateInvoice(
        Guid userId,
        Business? business = null,
        Customer? customer = null,
        string invoiceNumber = "INV-1001",
        DateTime? invoiceDate = null
    ) => new()
    {
        InvoiceNumber = invoiceNumber,
        InvoiceDate = invoiceDate ?? new DateTime(2026, 1, 15),
        BusinessId = business?.Id,
        Business = business,
        BusinessName = business?.Name ?? "Acme Studio",
        BusinessTagline = business?.Tagline ?? "Design and development",
        BusinessAddress = business?.Address ?? "1 Main Road",
        BusinessEmail = business?.Email ?? "hello@acme.test",
        BusinessPhone = business?.Phone ?? "555-0101",
        BusinessWebsite = business?.Website ?? "https://acme.test",
        CustomerId = customer?.Id,
        Customer = customer,
        CustomerName = customer?.Name ?? "Jane Customer",
        CustomerAddress = customer?.Address ?? "10 Customer Lane",
        CustomerEmail = customer?.Email ?? "jane@example.test",
        CustomerPhone = customer?.Phone ?? "555-0201",
        UserId = userId,
    };

    public static InvoiceItem CreateInvoiceItem(
        string description = "Consulting",
        decimal quantity = 1m,
        decimal rate = 100m,
        int order = 0
    ) => new()
    {
        Description = description,
        Quantity = quantity,
        Rate = rate,
        Order = order,
    };

    public static InvoiceDiscount CreateInvoiceDiscount(
        InvoiceDiscountType type = InvoiceDiscountType.Fixed,
        decimal amount = 10m,
        string description = "Discount"
    ) => new()
    {
        Description = description,
        Amount = amount,
        Type = type,
    };

    public static BusinessEditDto CreateBusinessEditDto(
        string name = "New Business",
        CurrencyCode defaultCurrency = CurrencyCode.ZAR
    ) => new()
    {
        Name = name,
        Tagline = "Tagline",
        Address = "20 Business Road",
        Email = "business@example.test",
        Phone = "555-0301",
        Website = "https://business.test",
        DefaultCurrency = defaultCurrency,
        DefaultPaymentInstructions = "Pay by Friday.",
    };

    public static CustomerEditDto CreateCustomerEditDto(string name = "New Customer") => new()
    {
        Name = name,
        Email = "customer@example.test",
        Phone = "555-0401",
        Address = "30 Customer Road",
    };

    public static InvoiceEditDto CreateInvoiceEditDto(
        string invoiceNumber = "INV-2001",
        Business? business = null,
        Customer? customer = null
    ) => new()
    {
        InvoiceNumber = invoiceNumber,
        InvoiceDate = new DateTime(2026, 2, 10),
        PaymentStatus = InvoicePaymentStatus.Unpaid,
        TotalAmount = 99999m,
        Currency = CurrencyCode.USD,
        PaymentInstructions = "Please pay promptly.",
        Items =
        [
            new InvoiceItemEditDto
            {
                Description = "Consulting",
                Quantity = 2.5m,
                Rate = 120m,
                Order = 1,
            },
            new InvoiceItemEditDto
            {
                Description = "Design",
                Quantity = 1m,
                Rate = 250m,
                Order = 0,
            },
        ],
        Discounts =
        [
            new InvoiceDiscountEditDto
            {
                Description = "Early payment",
                Amount = 10m,
                Type = InvoiceDiscountType.Percentage,
            },
            new InvoiceDiscountEditDto
            {
                Description = "Loyalty credit",
                Amount = 25m,
                Type = InvoiceDiscountType.Fixed,
            },
        ],
        BusinessId = business?.Id,
        BusinessName = business?.Name ?? "Acme Studio",
        BusinessTagline = business?.Tagline ?? "Design and development",
        BusinessAddress = business?.Address ?? "1 Main Road",
        BusinessEmail = business?.Email ?? "hello@acme.test",
        BusinessPhone = business?.Phone ?? "555-0101",
        BusinessWebsite = business?.Website ?? "https://acme.test",
        ShouldSaveBusiness = false,
        CustomerId = customer?.Id,
        CustomerName = customer?.Name ?? "Jane Customer",
        CustomerAddress = customer?.Address ?? "10 Customer Lane",
        CustomerEmail = customer?.Email ?? "jane@example.test",
        CustomerPhone = customer?.Phone ?? "555-0201",
        ShouldSaveCustomer = false,
    };
}
