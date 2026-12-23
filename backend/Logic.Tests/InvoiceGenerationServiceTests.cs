using System.Text;
using Logic.Models;
using Logic.Services;
using QuestPDF.Infrastructure;

namespace Logic.Tests;

public class InvoiceGenerationServiceTests
{
    public InvoiceGenerationServiceTests()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private static Invoice CreateInvoice(CurrencyCode currency) => new()
    {
        InvoiceNumber = "INV-0001",
        InvoiceDate = new DateTime(2025, 10, 15),
        Currency = currency,
        BusinessName = "Acme Studio",
        BusinessTagline = "Design & Development",
        BusinessAddress = "123 Main Street, Cape Town, 8001",
        BusinessEmail = "billing@acme.example",
        BusinessPhone = "+27 21 555 0100",
        BusinessWebsite = "https://acme.example",
        CustomerName = "Jane Doe",
        CustomerAddress = "456 Oak Avenue, Johannesburg, 2000",
        CustomerEmail = "jane@example.com",
        CustomerPhone = "+27 11 555 0199",
        PaymentInstructions = "Please pay within 30 days.",
        Items =
        [
            new InvoiceItem { Description = "Consulting services", Quantity = 2.5m, Rate = 120.00m, Order = 1 },
            new InvoiceItem { Description = "Café branding — naïve façade", Quantity = 1, Rate = 250.00m, Order = 0 },
        ],
        Discounts =
        [
            new InvoiceDiscount { Description = "Early payment", Amount = 10, Type = InvoiceDiscountType.Percentage },
            new InvoiceDiscount { Description = "Loyalty credit", Amount = 25, Type = InvoiceDiscountType.Fixed },
        ],
    };

    [Theory]
    [InlineData(CurrencyCode.USD)]
    [InlineData(CurrencyCode.EUR)]
    [InlineData(CurrencyCode.ZAR)]
    public void Generate_ReturnsValidPdf_ForSupportedCurrencies(CurrencyCode currency)
    {
        var invoice = CreateInvoice(currency);
        var service = new InvoiceGenerationService();

        var pdf = service.Generate(invoice);

        Assert.NotNull(pdf);
        Assert.True(pdf.Length > 1_000, $"Expected a non-trivial PDF, got {pdf.Length} bytes.");

        var header = Encoding.ASCII.GetString(pdf, 0, 5);
        Assert.Equal("%PDF-", header);

        var tailLength = Math.Min(64, pdf.Length);
        var tail = Encoding.ASCII.GetString(pdf, pdf.Length - tailLength, tailLength);
        Assert.Contains("%%EOF", tail);
    }
}
