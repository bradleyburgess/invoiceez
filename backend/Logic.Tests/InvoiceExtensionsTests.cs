using Logic.Extensions;
using Logic.Models;

namespace Logic.Tests;

public class InvoiceExtensionsTests
{
    private static Invoice CreateInvoice(
        IEnumerable<InvoiceItem>? items = null,
        IEnumerable<InvoiceDiscount>? discounts = null
    ) => new()
    {
        InvoiceNumber = "INV-0001",
        InvoiceDate = new DateTime(2026, 1, 15),
        BusinessName = "Acme Studio",
        BusinessAddress = "1 Main Road",
        BusinessEmail = "hello@acme.test",
        BusinessPhone = "555-0101",
        CustomerName = "Jane Customer",
        CustomerAddress = "10 Customer Lane",
        CustomerEmail = "jane@example.test",
        CustomerPhone = "555-0201",
        Items = items?.ToList() ?? [],
        Discounts = discounts?.ToList() ?? [],
    };

    [Fact]
    public void CalculateTotalAmount_WithNoItemsOrDiscounts_ReturnsZero()
    {
        var invoice = CreateInvoice();

        Assert.Equal(0m, invoice.CalculateTotalAmount());
    }

    [Fact]
    public void CalculateTotalAmount_WithItemsOnly_ReturnsItemSubtotal()
    {
        var invoice = CreateInvoice(items:
        [
            new InvoiceItem { Quantity = 2.5m, Rate = 120m },
            new InvoiceItem { Quantity = 0.5m, Rate = 80m },
        ]);

        Assert.Equal(340m, invoice.CalculateTotalAmount());
    }

    [Fact]
    public void CalculateTotalAmount_WithFixedDiscount_SubtractsFixedAmount()
    {
        var invoice = CreateInvoice(
            items: [new InvoiceItem { Quantity = 2m, Rate = 100m }],
            discounts:
            [
                new InvoiceDiscount { Type = InvoiceDiscountType.Fixed, Amount = 25m },
            ]
        );

        Assert.Equal(175m, invoice.CalculateTotalAmount());
    }

    [Fact]
    public void CalculateTotalAmount_WithPercentageDiscount_SubtractsPercentageOfSubtotal()
    {
        var invoice = CreateInvoice(
            items: [new InvoiceItem { Quantity = 2m, Rate = 100m }],
            discounts:
            [
                new InvoiceDiscount { Type = InvoiceDiscountType.Percentage, Amount = 10m },
            ]
        );

        Assert.Equal(180m, invoice.CalculateTotalAmount());
    }

    [Fact]
    public void CalculateTotalAmount_WithCombinedDiscounts_SubtractsEachDiscount()
    {
        var invoice = CreateInvoice(
            items:
            [
                new InvoiceItem { Quantity = 2.5m, Rate = 120m },
                new InvoiceItem { Quantity = 1m, Rate = 250m },
            ],
            discounts:
            [
                new InvoiceDiscount { Type = InvoiceDiscountType.Percentage, Amount = 10m },
                new InvoiceDiscount { Type = InvoiceDiscountType.Fixed, Amount = 25m },
            ]
        );

        Assert.Equal(470m, invoice.CalculateTotalAmount());
    }

    [Fact]
    public void CalculateTotalAmount_WithMultiplePercentages_UsesOriginalItemSubtotalForEach()
    {
        var invoice = CreateInvoice(
            items: [new InvoiceItem { Quantity = 2m, Rate = 100m }],
            discounts:
            [
                new InvoiceDiscount { Type = InvoiceDiscountType.Percentage, Amount = 10m },
                new InvoiceDiscount { Type = InvoiceDiscountType.Percentage, Amount = 5m },
            ]
        );

        Assert.Equal(170m, invoice.CalculateTotalAmount());
    }

    [Fact]
    public void CalculateTotalAmount_WithZeroValues_ReturnsZero()
    {
        var invoice = CreateInvoice(
            items: [new InvoiceItem { Quantity = 0m, Rate = 100m }],
            discounts:
            [
                new InvoiceDiscount { Type = InvoiceDiscountType.Fixed, Amount = 0m },
                new InvoiceDiscount { Type = InvoiceDiscountType.Percentage, Amount = 0m },
            ]
        );

        Assert.Equal(0m, invoice.CalculateTotalAmount());
    }
}
