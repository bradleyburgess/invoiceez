using Api.Controllers;
using Api.DTOs;
using Api.DTOs.Invoice;
using Api.Services;
using Logic.Database;
using Logic.Models;
using Logic.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests;

public class InvoicesControllerTests
{
    private static InvoicesController CreateController(
        Support.TestDatabase database,
        IUserContextService? userContext = null,
        IInvoiceGenerationService? generationService = null
    )
    {
        var controller = new InvoicesController(
            database.Context,
            userContext ?? new Support.StubUserContextService(Support.TestDatabase.CurrentUserId),
            generationService ?? new StubInvoiceGenerationService(),
            NullLogger<InvoicesController>.Instance
        );
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext(),
        };
        return controller;
    }

    private static async Task<(Business Business, Customer Customer, Invoice Invoice)> SeedLinkedInvoice(
        Support.TestDatabase database,
        Guid userId
    )
    {
        var business = Support.TestData.CreateBusiness(userId);
        var customer = Support.TestData.CreateCustomer(userId);
        database.Context.Businesses.Add(business);
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        var invoice = Support.TestData.CreateInvoice(userId, business, customer);
        invoice.Items.Add(Support.TestData.CreateInvoiceItem("First", 1m, 100m, 0));
        database.Context.Invoices.Add(invoice);
        await database.Context.SaveChangesAsync();
        return (business, customer, invoice);
    }

    [Fact]
    public async Task GetUserInvoices_ReturnsOnlyOwnedInvoicesWithSummaryCounts()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var currentBusiness = Support.TestData.CreateBusiness(Support.TestDatabase.CurrentUserId);
        var otherBusiness = Support.TestData.CreateBusiness(Support.TestDatabase.OtherUserId);
        database.Context.Businesses.AddRange(currentBusiness, otherBusiness);
        await database.Context.SaveChangesAsync();
        var currentInvoice = Support.TestData.CreateInvoice(
            Support.TestDatabase.CurrentUserId,
            currentBusiness,
            invoiceNumber: "CURRENT"
        );
        currentInvoice.Items.Add(Support.TestData.CreateInvoiceItem());
        currentInvoice.Items.Add(Support.TestData.CreateInvoiceItem("Second"));
        currentInvoice.Discounts.Add(Support.TestData.CreateInvoiceDiscount());
        var otherInvoice = Support.TestData.CreateInvoice(
            Support.TestDatabase.OtherUserId,
            otherBusiness,
            invoiceNumber: "OTHER"
        );
        database.Context.Invoices.AddRange(currentInvoice, otherInvoice);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.GetUserInvoices();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<InvoiceListDto>>(ok.Value);
        var summary = Assert.Single(response.Data!.Invoices);
        Assert.Equal("CURRENT", summary.InvoiceNumber);
        Assert.Equal(2, summary.ItemCount);
        Assert.Equal(1, summary.DiscountCount);
        Assert.Equal(Support.TestDatabase.CurrentUserId, summary.UserId);
        Assert.Equal(currentBusiness.Name, summary.BusinessName);
    }

    [Fact]
    public async Task GetBusinessInvoices_ReturnsInvoicesForOwnedBusiness()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var ownedBusiness = Support.TestData.CreateBusiness(Support.TestDatabase.CurrentUserId, "Owned");
        var otherOwnedBusiness = Support.TestData.CreateBusiness(Support.TestDatabase.CurrentUserId, "Second");
        var otherUsersBusiness = Support.TestData.CreateBusiness(Support.TestDatabase.OtherUserId, "Other");
        database.Context.Businesses.AddRange(ownedBusiness, otherOwnedBusiness, otherUsersBusiness);
        await database.Context.SaveChangesAsync();
        database.Context.Invoices.AddRange(
            Support.TestData.CreateInvoice(Support.TestDatabase.CurrentUserId, ownedBusiness, invoiceNumber: "OWNED"),
            Support.TestData.CreateInvoice(Support.TestDatabase.CurrentUserId, otherOwnedBusiness, invoiceNumber: "SECOND"),
            Support.TestData.CreateInvoice(Support.TestDatabase.OtherUserId, otherUsersBusiness, invoiceNumber: "OTHER")
        );
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.GetBusinessInvoices(ownedBusiness.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<InvoiceListDto>>(ok.Value);
        Assert.Equal("OWNED", Assert.Single(response.Data!.Invoices).InvoiceNumber);
    }

    [Fact]
    public async Task GetBusinessInvoices_ForMissingOrOtherUsersBusiness_ReturnsNotFound()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var otherBusiness = Support.TestData.CreateBusiness(Support.TestDatabase.OtherUserId);
        database.Context.Businesses.Add(otherBusiness);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        Assert.IsType<NotFoundObjectResult>((await controller.GetBusinessInvoices(otherBusiness.Id)).Result);
        Assert.IsType<NotFoundObjectResult>((await controller.GetBusinessInvoices(Guid.NewGuid())).Result);
    }

    [Fact]
    public async Task GetInvoiceById_ReturnsOwnedDetailWithOrderedItems()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (business, customer, invoice) = await SeedLinkedInvoice(
            database,
            Support.TestDatabase.CurrentUserId
        );
        invoice.Items.Clear();
        invoice.Items.Add(Support.TestData.CreateInvoiceItem("Second", order: 2));
        invoice.Items.Add(Support.TestData.CreateInvoiceItem("First", order: 0));
        invoice.Discounts.Add(Support.TestData.CreateInvoiceDiscount());
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.GetInvoiceById(invoice.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<InvoiceDetailDto>>(ok.Value);
        var detail = response.Data!;
        Assert.Equal(invoice.Id, detail.Id);
        Assert.Equal(business.Name, detail.BusinessName);
        Assert.Equal(customer.Name, detail.CustomerName);
        Assert.Equal(["First", "Second"], detail.Items.Select(item => item.Description));
        Assert.Single(detail.Discounts);
    }

    [Fact]
    public async Task GetInvoiceById_ForMissingOrOtherUsersInvoice_ReturnsNotFound()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (_, _, otherInvoice) = await SeedLinkedInvoice(database, Support.TestDatabase.OtherUserId);
        var controller = CreateController(database);

        Assert.IsType<NotFoundObjectResult>((await controller.GetInvoiceById(otherInvoice.Id)).Result);
        Assert.IsType<NotFoundObjectResult>((await controller.GetInvoiceById(Guid.NewGuid())).Result);
    }

    [Fact]
    public async Task CreateInvoice_PersistsSnapshotsChildrenAndCalculatedTotal()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var controller = CreateController(database);
        var dto = Support.TestData.CreateInvoiceEditDto();

        var result = await controller.CreateInvoice(dto);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<InvoiceDetailDto>>(ok.Value);
        Assert.Equal(470m, response.Data!.TotalAmount);
        var invoice = await database.Context.Invoices
            .Include(i => i.Items)
            .Include(i => i.Discounts)
            .SingleAsync();
        Assert.Equal(Support.TestDatabase.CurrentUserId, invoice.UserId);
        Assert.Equal(470m, invoice.TotalAmount);
        Assert.Equal(dto.InvoiceNumber, invoice.InvoiceNumber);
        Assert.Equal(dto.BusinessName, invoice.BusinessName);
        Assert.Equal(dto.BusinessAddress, invoice.BusinessAddress);
        Assert.Equal(dto.BusinessEmail, invoice.BusinessEmail);
        Assert.Equal(dto.CustomerName, invoice.CustomerName);
        Assert.Equal(dto.CustomerEmail, invoice.CustomerEmail);
        Assert.Equal(dto.Currency, invoice.Currency);
        Assert.Equal(dto.PaymentInstructions, invoice.PaymentInstructions);
        Assert.Equal(2, invoice.Items.Count);
        Assert.Equal(2, invoice.Discounts.Count);
    }

    [Fact]
    public async Task CreateInvoice_WithSaveFlagsAndNoExistingIds_CreatesBusinessAndCustomer()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var dto = Support.TestData.CreateInvoiceEditDto();
        dto.ShouldSaveBusiness = true;
        dto.ShouldSaveCustomer = true;
        var controller = CreateController(database);

        var result = await controller.CreateInvoice(dto);

        Assert.IsType<OkObjectResult>(result.Result);
        var business = await database.Context.Businesses.SingleAsync();
        var customer = await database.Context.Customers.SingleAsync();
        Assert.Equal(Support.TestDatabase.CurrentUserId, business.UserId);
        Assert.Equal(Support.TestDatabase.CurrentUserId, customer.UserId);
        var invoice = await database.Context.Invoices.SingleAsync();
        Assert.Equal(business.Id, invoice.BusinessId);
        Assert.Equal(customer.Id, invoice.CustomerId);
    }

    [Fact]
    public async Task CreateInvoice_WithSaveFlags_UpdatesOwnedExistingBusinessAndCustomer()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var business = Support.TestData.CreateBusiness(Support.TestDatabase.CurrentUserId, "Old Business");
        var customer = Support.TestData.CreateCustomer(Support.TestDatabase.CurrentUserId, "Old Customer");
        database.Context.Businesses.Add(business);
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        var dto = Support.TestData.CreateInvoiceEditDto(business: business, customer: customer);
        dto.ShouldSaveBusiness = true;
        dto.ShouldSaveCustomer = true;
        dto.BusinessName = "Updated Business";
        dto.BusinessAddress = "Updated Address";
        dto.BusinessEmail = "updated-business@example.test";
        dto.CustomerName = "Updated Customer";
        dto.CustomerAddress = "Updated Customer Address";
        dto.CustomerEmail = "updated-customer@example.test";
        var controller = CreateController(database);

        var result = await controller.CreateInvoice(dto);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Single(await database.Context.Businesses.ToListAsync());
        Assert.Single(await database.Context.Customers.ToListAsync());
        await database.Context.Entry(business).ReloadAsync();
        await database.Context.Entry(customer).ReloadAsync();
        Assert.Equal("Updated Business", business.Name);
        Assert.Equal("Updated Address", business.Address);
        Assert.Equal("Updated Customer", customer.Name);
        Assert.Equal("Updated Customer Address", customer.Address);
        var invoice = await database.Context.Invoices.SingleAsync();
        Assert.Equal(business.Id, invoice.BusinessId);
        Assert.Equal(customer.Id, invoice.CustomerId);
    }

    [Fact]
    public async Task CreateInvoice_WithoutSaveFlags_DoesNotCreateBusinessOrCustomer()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var controller = CreateController(database);
        var dto = Support.TestData.CreateInvoiceEditDto();

        var result = await controller.CreateInvoice(dto);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Empty(await database.Context.Businesses.ToListAsync());
        Assert.Empty(await database.Context.Customers.ToListAsync());
        Assert.Single(await database.Context.Invoices.ToListAsync());
    }

    [Fact]
    public async Task CreateInvoice_WithSaveFlags_DoesNotModifyOtherUsersBusinessOrCustomer()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var otherBusiness = Support.TestData.CreateBusiness(Support.TestDatabase.OtherUserId, "Other Business");
        var otherCustomer = Support.TestData.CreateCustomer(Support.TestDatabase.OtherUserId, "Other Customer");
        database.Context.Businesses.Add(otherBusiness);
        database.Context.Customers.Add(otherCustomer);
        await database.Context.SaveChangesAsync();
        var dto = Support.TestData.CreateInvoiceEditDto(business: otherBusiness, customer: otherCustomer);
        dto.ShouldSaveBusiness = true;
        dto.ShouldSaveCustomer = true;
        dto.BusinessName = "Attempted Change";
        dto.CustomerName = "Attempted Change";
        var controller = CreateController(database);

        var result = await controller.CreateInvoice(dto);

        Assert.IsType<OkObjectResult>(result.Result);
        await database.Context.Entry(otherBusiness).ReloadAsync();
        await database.Context.Entry(otherCustomer).ReloadAsync();
        Assert.Equal("Other Business", otherBusiness.Name);
        Assert.Equal("Other Customer", otherCustomer.Name);
        var ownedBusiness = await database.Context.Businesses.SingleAsync(b => b.UserId == Support.TestDatabase.CurrentUserId);
        var ownedCustomer = await database.Context.Customers.SingleAsync(c => c.UserId == Support.TestDatabase.CurrentUserId);
        Assert.NotEqual(otherBusiness.Id, ownedBusiness.Id);
        Assert.NotEqual(otherCustomer.Id, ownedCustomer.Id);
    }

    [Fact]
    public async Task UpdateInvoice_ReplacesChildrenAndRecalculatesTotal()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (_, _, invoice) = await SeedLinkedInvoice(database, Support.TestDatabase.CurrentUserId);
        var retainedItem = invoice.Items.Single();
        retainedItem.Description = "Old Description";
        var removedItem = Support.TestData.CreateInvoiceItem("Removed", 1m, 10m, 1);
        invoice.Items.Add(removedItem);
        var retainedDiscount = Support.TestData.CreateInvoiceDiscount(InvoiceDiscountType.Fixed, 10m, "Old Discount");
        invoice.Discounts.Add(retainedDiscount);
        invoice.ModifiedAtUtc = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await database.Context.SaveChangesAsync();
        var dto = Support.TestData.CreateInvoiceEditDto(invoiceNumber: "UPDATED");
        dto.Items =
        [
            new InvoiceItemEditDto
            {
                Id = retainedItem.Id,
                Description = "Retained Updated",
                Quantity = 2m,
                Rate = 100m,
                Order = 0,
            },
            new InvoiceItemEditDto
            {
                Description = "New Item",
                Quantity = 1m,
                Rate = 50m,
                Order = 1,
            },
        ];
        dto.Discounts =
        [
            new InvoiceDiscountEditDto
            {
                Id = retainedDiscount.Id,
                Description = "Updated Discount",
                Amount = 25m,
                Type = InvoiceDiscountType.Fixed,
            },
        ];
        var controller = CreateController(database);

        var result = await controller.UpdateInvoice(invoice.Id, dto);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<InvoiceDetailDto>>(ok.Value);
        Assert.Equal(225m, response.Data!.TotalAmount);
        var saved = await database.Context.Invoices
            .AsNoTracking()
            .Include(i => i.Items)
            .Include(i => i.Discounts)
            .SingleAsync(i => i.Id == invoice.Id);
        Assert.Equal("UPDATED", saved.InvoiceNumber);
        Assert.Equal(225m, saved.TotalAmount);
        Assert.Equal(2, saved.Items.Count);
        Assert.Contains(saved.Items, item => item.Id == retainedItem.Id && item.Description == "Retained Updated");
        Assert.Contains(saved.Items, item => item.Description == "New Item");
        Assert.DoesNotContain(saved.Items, item => item.Id == removedItem.Id);
        var discount = Assert.Single(saved.Discounts);
        Assert.Equal(retainedDiscount.Id, discount.Id);
        Assert.Equal("Updated Discount", discount.Description);
        Assert.True(saved.ModifiedAtUtc > new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task UpdateInvoice_ForOtherUsersInvoice_ReturnsNotFoundAndLeavesEverythingUnchanged()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (_, _, invoice) = await SeedLinkedInvoice(database, Support.TestDatabase.OtherUserId);
        var originalItemId = invoice.Items.Single().Id;
        var controller = CreateController(database);
        var dto = Support.TestData.CreateInvoiceEditDto(invoiceNumber: "HACKED");

        var result = await controller.UpdateInvoice(invoice.Id, dto);

        Assert.IsType<NotFoundObjectResult>(result.Result);
        var saved = await database.Context.Invoices
            .AsNoTracking()
            .Include(i => i.Items)
            .Include(i => i.Discounts)
            .SingleAsync(i => i.Id == invoice.Id);
        Assert.Equal("INV-1001", saved.InvoiceNumber);
        Assert.Equal(originalItemId, Assert.Single(saved.Items).Id);
        Assert.Empty(saved.Discounts);
    }

    [Fact]
    public async Task UpdateInvoice_WithSaveFlags_UpdatesOnlyOwnedRelatedRecords()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (business, customer, invoice) = await SeedLinkedInvoice(
            database,
            Support.TestDatabase.CurrentUserId
        );
        var dto = Support.TestData.CreateInvoiceEditDto(invoiceNumber: "UPDATED", business: business, customer: customer);
        dto.ShouldSaveBusiness = true;
        dto.ShouldSaveCustomer = true;
        dto.BusinessName = "Business Updated From Invoice";
        dto.CustomerName = "Customer Updated From Invoice";
        var controller = CreateController(database);

        var result = await controller.UpdateInvoice(invoice.Id, dto);

        Assert.IsType<OkObjectResult>(result.Result);
        await database.Context.Entry(business).ReloadAsync();
        await database.Context.Entry(customer).ReloadAsync();
        Assert.Equal("Business Updated From Invoice", business.Name);
        Assert.Equal("Customer Updated From Invoice", customer.Name);
    }

    [Fact]
    public async Task DeleteInvoice_RemovesOwnedInvoiceAndCascadesChildren()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (_, _, invoice) = await SeedLinkedInvoice(database, Support.TestDatabase.CurrentUserId);
        invoice.Discounts.Add(Support.TestData.CreateInvoiceDiscount());
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.DeleteInvoice(invoice.Id);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Null(await database.Context.Invoices.FindAsync(invoice.Id));
        Assert.Empty(await database.Context.InvoiceItems.AsNoTracking().ToListAsync());
        Assert.Empty(await database.Context.InvoiceDiscounts.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task DeleteInvoice_ForOtherUsersInvoice_ReturnsNotFoundAndPreservesRecords()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (_, _, invoice) = await SeedLinkedInvoice(database, Support.TestDatabase.OtherUserId);
        var controller = CreateController(database);

        var result = await controller.DeleteInvoice(invoice.Id);

        Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.NotNull(await database.Context.Invoices.FindAsync(invoice.Id));
        Assert.Single(await database.Context.InvoiceItems.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task DuplicateInvoice_CreatesIndependentCopy()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (business, customer, invoice) = await SeedLinkedInvoice(
            database,
            Support.TestDatabase.CurrentUserId
        );
        invoice.PaymentStatus = InvoicePaymentStatus.Paid;
        invoice.TotalAmount = 450m;
        invoice.Items.Clear();
        invoice.Items.Add(Support.TestData.CreateInvoiceItem("Later", 2m, 100m, 2));
        invoice.Items.Add(Support.TestData.CreateInvoiceItem("Earlier", 1m, 50m, 0));
        invoice.Discounts.Add(Support.TestData.CreateInvoiceDiscount(InvoiceDiscountType.Percentage, 10m, "Ten percent"));
        await database.Context.SaveChangesAsync();
        var originalItemIds = invoice.Items.Select(i => i.Id).ToHashSet();
        var originalDiscountIds = invoice.Discounts.Select(d => d.Id).ToHashSet();
        var controller = CreateController(database);

        var result = await controller.DuplicateInvoice(invoice.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<InvoiceDetailDto>>(ok.Value);
        var copy = response.Data!;
        Assert.NotEqual(invoice.Id, copy.Id);
        Assert.Equal("INV-1001_COPY", copy.InvoiceNumber);
        Assert.Equal(InvoicePaymentStatus.Unpaid, copy.PaymentStatus);
        Assert.Equal(450m, copy.TotalAmount);
        Assert.Equal(business.Id, copy.BusinessId);
        Assert.Equal(customer.Id, copy.CustomerId);
        Assert.Equal(invoice.BusinessName, copy.BusinessName);
        Assert.Equal(invoice.CustomerEmail, copy.CustomerEmail);
        Assert.Equal([0, 2], copy.Items.Select(i => i.Order));
        Assert.All(copy.Items, item => Assert.DoesNotContain(item.Id, originalItemIds));
        Assert.All(copy.Discounts, discount => Assert.DoesNotContain(discount.Id, originalDiscountIds));
        var source = await database.Context.Invoices
            .AsNoTracking()
            .Include(i => i.Items)
            .Include(i => i.Discounts)
            .SingleAsync(i => i.Id == invoice.Id);
        Assert.Equal(InvoicePaymentStatus.Paid, source.PaymentStatus);
        Assert.Equal(2, source.Items.Count);
        Assert.Single(source.Discounts);
        Assert.Equal(2, await database.Context.Invoices.AsNoTracking().CountAsync());
        var firstCopyItem = copy.Items.First();
        firstCopyItem.Description = "Mutated DTO";
        var sourceAfter = await database.Context.Invoices
            .AsNoTracking()
            .Include(i => i.Items)
            .SingleAsync(i => i.Id == invoice.Id);
        Assert.DoesNotContain(sourceAfter.Items, item => item.Description == "Mutated DTO");
    }

    [Fact]
    public async Task UpdateInvoiceStatus_UpdatesOwnedInvoice()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (_, _, invoice) = await SeedLinkedInvoice(database, Support.TestDatabase.CurrentUserId);
        var controller = CreateController(database);

        var result = await controller.UpdateInvoiceStatus(invoice.Id, InvoicePaymentStatus.Paid);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<InvoiceSummaryDto>>(ok.Value);
        Assert.Equal(InvoicePaymentStatus.Paid, response.Data!.PaymentStatus);
        await database.Context.Entry(invoice).ReloadAsync();
        Assert.Equal(InvoicePaymentStatus.Paid, invoice.PaymentStatus);
    }

    [Fact]
    public async Task UpdateInvoiceStatus_ForOtherUsersInvoice_ReturnsNotFound()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (_, _, invoice) = await SeedLinkedInvoice(database, Support.TestDatabase.OtherUserId);
        var controller = CreateController(database);

        var result = await controller.UpdateInvoiceStatus(invoice.Id, InvoicePaymentStatus.Paid);

        Assert.IsType<NotFoundObjectResult>(result.Result);
        await database.Context.Entry(invoice).ReloadAsync();
        Assert.Equal(InvoicePaymentStatus.Unpaid, invoice.PaymentStatus);
    }

    [Fact]
    public async Task GenerateInvoiceNumber_CountsOnlyCurrentUsersInvNumberedInvoicesOnThatDate()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var date = new DateTime(2026, 1, 15);
        database.Context.Invoices.AddRange(
            Support.TestData.CreateInvoice(Support.TestDatabase.CurrentUserId, invoiceNumber: "INV-A", invoiceDate: date),
            Support.TestData.CreateInvoice(Support.TestDatabase.CurrentUserId, invoiceNumber: "INV-B", invoiceDate: date),
            Support.TestData.CreateInvoice(Support.TestDatabase.CurrentUserId, invoiceNumber: "CUSTOM", invoiceDate: date),
            Support.TestData.CreateInvoice(Support.TestDatabase.CurrentUserId, invoiceNumber: "INV-C", invoiceDate: date.AddDays(1)),
            Support.TestData.CreateInvoice(Support.TestDatabase.OtherUserId, invoiceNumber: "INV-D", invoiceDate: date)
        );
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.GenerateInvoiceNumber(date);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<string>>(ok.Value);
        Assert.Equal("INV20260115003", response.Data);
    }

    [Fact]
    public async Task ValidateInvoiceNumber_ReturnsFalseForCurrentUsersDuplicate()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        database.Context.Invoices.Add(
            Support.TestData.CreateInvoice(Support.TestDatabase.CurrentUserId, invoiceNumber: "INV-DUP")
        );
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.ValidateInvoiceNumber("INV-DUP", null);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<bool>>(ok.Value);
        Assert.False(response.Data);
    }

    [Fact]
    public async Task ValidateInvoiceNumber_AllowsSameNumberForAnotherUser()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        database.Context.Invoices.Add(
            Support.TestData.CreateInvoice(Support.TestDatabase.OtherUserId, invoiceNumber: "INV-SAME")
        );
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.ValidateInvoiceNumber("INV-SAME", null);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<bool>>(ok.Value);
        Assert.True(response.Data);
    }

    [Fact]
    public async Task ValidateInvoiceNumber_ExcludesInvoiceBeingEdited()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var invoice = Support.TestData.CreateInvoice(
            Support.TestDatabase.CurrentUserId,
            invoiceNumber: "INV-EDIT"
        );
        database.Context.Invoices.Add(invoice);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.ValidateInvoiceNumber("INV-EDIT", invoice.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<bool>>(ok.Value);
        Assert.True(response.Data);
    }

    [Fact]
    public async Task GenerateInvoicePdf_ReturnsGeneratedBytesAndInvoiceFilename()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (_, _, invoice) = await SeedLinkedInvoice(database, Support.TestDatabase.CurrentUserId);
        var generation = new StubInvoiceGenerationService();
        var controller = CreateController(database, generationService: generation);

        var result = await controller.GenerateInvoicePdf(invoice.Id);

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal(generation.Bytes, file.FileContents);
        Assert.Equal($"{invoice.InvoiceNumber}.pdf", file.FileDownloadName);
        Assert.Equal(1, generation.CallCount);
        Assert.Equal(invoice.Id, generation.LastInvoice!.Id);
    }

    [Fact]
    public async Task GenerateInvoicePdf_ForMissingInvoice_ReturnsNotFoundWithoutGenerating()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var generation = new StubInvoiceGenerationService();
        var controller = CreateController(database, generationService: generation);

        var result = await controller.GenerateInvoicePdf(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result);
        Assert.Equal(0, generation.CallCount);
    }

    [Fact]
    public async Task GenerateInvoicePdf_ForOtherUsersInvoice_ReturnsUnauthorizedWithoutGenerating()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (_, _, invoice) = await SeedLinkedInvoice(database, Support.TestDatabase.OtherUserId);
        var generation = new StubInvoiceGenerationService();
        var controller = CreateController(database, generationService: generation);

        var result = await controller.GenerateInvoicePdf(invoice.Id);

        Assert.IsType<UnauthorizedResult>(result);
        Assert.Equal(0, generation.CallCount);
    }

    [Fact]
    public async Task ActionsUsingGetUserId_WithFailedUserContext_ReturnUnauthorizedAndDoNotWrite()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var (business, customer, invoice) = await SeedLinkedInvoice(
            database,
            Support.TestDatabase.CurrentUserId
        );
        var dto = Support.TestData.CreateInvoiceEditDto(invoiceNumber: "NEW", business: business, customer: customer);
        var controller = CreateController(
            database,
            new Support.FailingUserContextService(),
            new StubInvoiceGenerationService()
        );

        Assert.IsType<UnauthorizedObjectResult>((await controller.GetBusinessInvoices(business.Id)).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.GetInvoiceById(invoice.Id)).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.CreateInvoice(dto)).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.UpdateInvoice(invoice.Id, dto)).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.DeleteInvoice(invoice.Id)).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.DuplicateInvoice(invoice.Id)).Result);
        Assert.IsType<UnauthorizedObjectResult>(
            (await controller.UpdateInvoiceStatus(invoice.Id, InvoicePaymentStatus.Paid)).Result
        );
        Assert.IsType<UnauthorizedObjectResult>(
            (await controller.GenerateInvoiceNumber(new DateTime(2026, 1, 15))).Result
        );
        Assert.IsType<UnauthorizedObjectResult>(
            (await controller.ValidateInvoiceNumber("INV-1001", null)).Result
        );
        Assert.IsType<UnauthorizedResult>(await controller.GenerateInvoicePdf(invoice.Id));

        Assert.Single(await database.Context.Invoices.AsNoTracking().ToListAsync());
        Assert.Single(await database.Context.InvoiceItems.AsNoTracking().ToListAsync());
        Assert.Equal(InvoicePaymentStatus.Unpaid, (await database.Context.Invoices.AsNoTracking().SingleAsync()).PaymentStatus);
    }

    [Fact]
    public async Task GetUserInvoices_WhenUserCannotBeResolved_ReturnsNotFound()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var controller = CreateController(database, new Support.FailingUserContextService());

        var result = await controller.GetUserInvoices();

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    private sealed class StubInvoiceGenerationService : IInvoiceGenerationService
    {
        public byte[] Bytes { get; } = "%PDF-stub"u8.ToArray();
        public int CallCount { get; private set; }
        public Invoice? LastInvoice { get; private set; }

        public byte[] Generate(Invoice invoice)
        {
            CallCount++;
            LastInvoice = invoice;
            return Bytes;
        }
    }
}
