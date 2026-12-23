using System.Net;
using Api.DTOs;
using Api.DTOs.Business;
using Api.DTOs.Customer;
using Api.DTOs.Invoice;
using Api.IntegrationTests.Support;
using Logic.Database;
using Logic.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

public class InvoiceWorkflowTests(PostgreSqlContainerFixture postgres)
    : PostgreSqlIntegrationTestBase(postgres)
{
    [Fact]
    public async Task InvoiceCrud_PersistsDecimalTotalsRelationshipsAndPdf_AndDeleteCascades()
    {
        using var client = await this.CreateAuthorizedClientAsync();
        var business = await CreateBusinessAsync(client);
        var customer = await CreateCustomerAsync(client);
        var dto = CreateInvoiceDto(business, customer);

        var createResponse = await client.PostJsonAsync("/api/invoices", dto);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var createdBody = await createResponse.ReadApiAsync<InvoiceDetailDto>();
        var created = createdBody.Data!;
        Assert.Equal(470m, created.TotalAmount);
        Assert.Equal(2, created.Items.Count());
        Assert.Equal(2, created.Discounts.Count());

        await using (var scope = CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var invoice = await database.Invoices
                .AsNoTracking()
                .Include(i => i.Items)
                .Include(i => i.Discounts)
                .SingleAsync(i => i.Id == created.Id);
            Assert.Equal(470m, invoice.TotalAmount);
            Assert.Equal(business.Id, invoice.BusinessId);
            Assert.Equal(customer.Id, invoice.CustomerId);
            Assert.Contains(invoice.Items, item => item.Quantity == 2.5m && item.Rate == 120m);
            Assert.Equal(2, invoice.Items.Count);
            Assert.Equal(2, invoice.Discounts.Count);
        }

        var detailResponse = await client.GetAsync($"/api/invoices/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = (await detailResponse.ReadApiAsync<InvoiceDetailDto>()).Data!;
        Assert.Equal(business.Name, detail.BusinessName);
        Assert.Equal(customer.Name, detail.CustomerName);
        Assert.Equal(470m, detail.TotalAmount);

        var pdfResponse = await client.GetAsync($"/api/invoices/generate-invoice-pdf?invoiceId={created.Id}");
        Assert.Equal(HttpStatusCode.OK, pdfResponse.StatusCode);
        Assert.Equal("application/pdf", pdfResponse.Content.Headers.ContentType!.MediaType);
        var pdf = await pdfResponse.Content.ReadAsByteArrayAsync();
        Assert.True(pdf.Length > 1_000);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(pdf, 0, 5));

        var deleteResponse = await client.DeleteAsync($"/api/invoices/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);

        await using (var scope = CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await database.Invoices.AnyAsync(i => i.Id == created.Id));
            Assert.False(await database.InvoiceItems.AnyAsync(item => item.InvoiceId == created.Id));
            Assert.False(await database.InvoiceDiscounts.AnyAsync(discount => discount.InvoiceId == created.Id));
        }
    }

    [Fact]
    public async Task DeletingBusinessAndCustomer_PreservesInvoiceSnapshots()
    {
        using var client = await this.CreateAuthorizedClientAsync();
        var business = await CreateBusinessAsync(client);
        var customer = await CreateCustomerAsync(client);
        var dto = CreateInvoiceDto(business, customer);
        var createResponse = await client.PostJsonAsync("/api/invoices", dto);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var invoiceId = (await createResponse.ReadApiAsync<InvoiceDetailDto>()).Data!.Id;

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.DeleteAsync($"/api/businesses/{business.Id}")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.DeleteAsync($"/api/customers/{customer.Id}")).StatusCode
        );

        await using (var scope = CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var invoice = await database.Invoices.AsNoTracking().SingleAsync(i => i.Id == invoiceId);
            Assert.Null(invoice.BusinessId);
            Assert.Null(invoice.CustomerId);
            Assert.Equal(dto.BusinessName, invoice.BusinessName);
            Assert.Equal(dto.BusinessTagline, invoice.BusinessTagline);
            Assert.Equal(dto.BusinessAddress, invoice.BusinessAddress);
            Assert.Equal(dto.BusinessEmail, invoice.BusinessEmail);
            Assert.Equal(dto.BusinessPhone, invoice.BusinessPhone);
            Assert.Equal(dto.BusinessWebsite, invoice.BusinessWebsite);
            Assert.Equal(dto.CustomerName, invoice.CustomerName);
            Assert.Equal(dto.CustomerAddress, invoice.CustomerAddress);
            Assert.Equal(dto.CustomerEmail, invoice.CustomerEmail);
            Assert.Equal(dto.CustomerPhone, invoice.CustomerPhone);
        }

        var detailResponse = await client.GetAsync($"/api/invoices/{invoiceId}");
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = (await detailResponse.ReadApiAsync<InvoiceDetailDto>()).Data!;
        Assert.Null(detail.BusinessId);
        Assert.Null(detail.CustomerId);
        Assert.Equal(dto.BusinessName, detail.BusinessName);
        Assert.Equal(dto.CustomerName, detail.CustomerName);
    }

    private static async Task<BusinessDto> CreateBusinessAsync(HttpClient client)
    {
        var response = await client.PostJsonAsync(
            "/api/businesses",
            new BusinessEditDto
            {
                Name = "Workflow Studio",
                Tagline = "Design and Development",
                Address = "1 Main Road",
                Email = "workflow-business@example.test",
                Phone = "555-0101",
                Website = "https://workflow.example.test",
                DefaultCurrency = CurrencyCode.USD,
                DefaultPaymentInstructions = "Pay within 30 days.",
            }
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadApiAsync<BusinessDto>()).Data!;
    }

    private static async Task<CustomerDto> CreateCustomerAsync(HttpClient client)
    {
        var response = await client.PostJsonAsync(
            "/api/customers",
            new CustomerEditDto
            {
                Name = "Workflow Customer",
                Email = "workflow-customer@example.test",
                Phone = "555-0201",
                Address = "10 Customer Lane",
            }
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadApiAsync<CustomerDto>()).Data!;
    }

    private static InvoiceEditDto CreateInvoiceDto(BusinessDto business, CustomerDto customer) => new()
    {
        InvoiceNumber = "INV-WORKFLOW-1",
        InvoiceDate = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
        PaymentStatus = InvoicePaymentStatus.Unpaid,
        TotalAmount = 99_999m,
        Currency = CurrencyCode.USD,
        PaymentInstructions = "Please pay promptly.",
        Items =
        [
            new InvoiceItemEditDto
            {
                Description = "Consulting",
                Quantity = 2.5m,
                Rate = 120m,
                Order = 0,
            },
            new InvoiceItemEditDto
            {
                Description = "Design",
                Quantity = 1m,
                Rate = 250m,
                Order = 1,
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
        BusinessId = business.Id,
        BusinessName = business.Name,
        BusinessTagline = business.Tagline,
        BusinessAddress = business.Address,
        BusinessEmail = business.Email,
        BusinessPhone = business.Phone,
        BusinessWebsite = business.Website,
        CustomerId = customer.Id,
        CustomerName = customer.Name,
        CustomerAddress = customer.Address,
        CustomerEmail = customer.Email,
        CustomerPhone = customer.Phone,
    };
}
