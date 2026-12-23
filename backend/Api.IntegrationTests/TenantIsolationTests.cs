using System.Net;
using Api.DTOs;
using Api.DTOs.Customer;
using Api.DTOs.Invoice;
using Api.IntegrationTests.Support;
using Logic.Models;

namespace Api.IntegrationTests;

public class TenantIsolationTests(PostgreSqlContainerFixture postgres)
    : PostgreSqlIntegrationTestBase(postgres)
{
    [Fact]
    public async Task Customer_IsInvisibleAndImmutableToAnotherUser()
    {
        using var owner = await this.CreateAuthorizedClientAsync();
        using var other = await this.CreateAuthorizedClientAsync();
        var createResponse = await owner.PostJsonAsync(
            "/api/customers",
            new CustomerEditDto
            {
                Name = "Private Customer",
                Email = "private@example.test",
                Phone = "555-0201",
                Address = "10 Private Lane",
            }
        );
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.ReadApiAsync<CustomerDto>();
        var customerId = created.Data!.Id;

        var list = await other.GetAsync("/api/customers");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var listBody = await list.ReadApiAsync<IEnumerable<CustomerDto>>();
        Assert.Empty(listBody.Data!);

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/customers/{customerId}")).StatusCode);
        var updateResponse = await other.PutJsonAsync(
            $"/api/customers/{customerId}",
            new CustomerEditDto
            {
                Name = "Hacked",
                Email = "hacked@example.test",
                Phone = "555-0000",
                Address = "Hacked Address",
            }
        );
        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/customers/{customerId}")).StatusCode);

        var ownerResponse = await owner.GetAsync($"/api/customers/{customerId}");
        Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);
        var ownerCustomer = await ownerResponse.ReadApiAsync<CustomerDto>();
        Assert.Equal("Private Customer", ownerCustomer.Data!.Name);
    }

    [Fact]
    public async Task Invoice_IsInvisibleAndImmutableToAnotherUser()
    {
        using var owner = await this.CreateAuthorizedClientAsync();
        using var other = await this.CreateAuthorizedClientAsync();
        var createResponse = await owner.PostJsonAsync(
            "/api/invoices",
            CreateInvoiceDto("PRIVATE-1")
        );
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var created = await createResponse.ReadApiAsync<InvoiceDetailDto>();
        var invoiceId = created.Data!.Id;

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/invoices/{invoiceId}")).StatusCode);
        var updateResponse = await other.PutJsonAsync(
            $"/api/invoices/{invoiceId}",
            CreateInvoiceDto("HACKED-1")
        );
        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await other.DeleteAsync($"/api/invoices/{invoiceId}")).StatusCode
        );

        var ownerResponse = await owner.GetAsync($"/api/invoices/{invoiceId}");
        Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);
        var ownerInvoice = await ownerResponse.ReadApiAsync<InvoiceDetailDto>();
        Assert.Equal("PRIVATE-1", ownerInvoice.Data!.InvoiceNumber);
    }

    private static InvoiceEditDto CreateInvoiceDto(string invoiceNumber) => new()
    {
        InvoiceNumber = invoiceNumber,
        InvoiceDate = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
        Currency = CurrencyCode.USD,
        Items =
        [
            new InvoiceItemEditDto
            {
                Description = "Work",
                Quantity = 1,
                Rate = 100,
                Order = 0,
            },
        ],
        BusinessName = "Acme Studio",
        BusinessAddress = "1 Main Road",
        BusinessEmail = "hello@acme.test",
        BusinessPhone = "555-0101",
        CustomerName = "Jane Customer",
        CustomerAddress = "10 Customer Lane",
        CustomerEmail = "jane@example.test",
        CustomerPhone = "555-0201",
    };
}
