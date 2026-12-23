using Api.Controllers;
using Api.DTOs;
using Api.DTOs.Customer;
using Api.Services;
using Logic.Database;
using Logic.Models;
using Logic.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TestDatabase = Api.Tests.Support.TestDatabase;

namespace Api.Tests;

public class CustomersControllerTests
{
    private static readonly Guid CurrentUserId = Support.TestDatabase.CurrentUserId;
    private static readonly Guid OtherUserId = Support.TestDatabase.OtherUserId;

    private static CustomersController CreateController(TestDatabase database, IUserContextService? userContext = null) =>
        new(
            database.Context,
            userContext ?? new Support.StubUserContextService(CurrentUserId),
            NullLogger<CustomersController>.Instance
        );

    private static Customer MakeCustomer(Guid userId, string name, string email = "customer@example.test") =>
        new()
        {
            Name = name,
            Email = email,
            Phone = "555-0201",
            Address = "10 Customer Lane",
            UserId = userId,
        };

    private static CustomerEditDto MakeEditDto(string name = "Updated Customer") =>
        new()
        {
            Name = name,
            Email = "updated@example.test",
            Phone = "555-0299",
            Address = "99 Updated Road",
        };

    private static Invoice MakeInvoice(Guid userId, Guid customerId) =>
        new()
        {
            InvoiceNumber = "INV-1001",
            InvoiceDate = new DateTime(2026, 1, 15),
            BusinessName = "Acme Studio",
            BusinessAddress = "1 Main Road",
            BusinessEmail = "hello@acme.test",
            BusinessPhone = "555-0101",
            CustomerId = customerId,
            CustomerName = "Historical Customer Name",
            CustomerAddress = "Historical Address",
            CustomerEmail = "historical@example.test",
            CustomerPhone = "555-0199",
            UserId = userId,
        };

    [Fact]
    public async Task GetCustomers_ReturnsOnlyCurrentUsersCustomersOrderedByName()
    {
        await using var database = await TestDatabase.CreateAsync();
        var currentZulu = MakeCustomer(CurrentUserId, "Zulu");
        var currentAlpha = MakeCustomer(CurrentUserId, "Alpha");
        var otherBeta = MakeCustomer(OtherUserId, "Beta");
        database.Context.Customers.AddRange(currentZulu, currentAlpha, otherBeta);
        await database.Context.SaveChangesAsync();

        var controller = CreateController(database);

        var result = await controller.GetCustomers();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<IEnumerable<CustomerDto>>>(ok.Value);
        Assert.Equal(["Alpha", "Zulu"], response.Data!.Select(customer => customer.Name));
    }

    [Fact]
    public async Task GetCustomer_ReturnsNotFoundForAnotherUsersCustomer()
    {
        await using var database = await TestDatabase.CreateAsync();
        var otherCustomer = MakeCustomer(OtherUserId, "Other Customer");
        database.Context.Customers.Add(otherCustomer);
        await database.Context.SaveChangesAsync();

        var controller = CreateController(database);

        var result = await controller.GetCustomer(otherCustomer.Id);

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateCustomer_AssociatesCustomerWithCurrentUser()
    {
        await using var database = await TestDatabase.CreateAsync();
        var controller = CreateController(database);
        var dto = MakeEditDto("New Customer");

        var result = await controller.CreateCustomer(dto);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponse<CustomerDto>>(created.Value);
        Assert.Equal("New Customer", response.Data!.Name);
        var customer = await database.Context.Customers.SingleAsync();
        Assert.Equal(CurrentUserId, customer.UserId);
        Assert.Equal(dto.Name, customer.Name);
        Assert.Equal(dto.Email, customer.Email);
        Assert.Equal(dto.Phone, customer.Phone);
        Assert.Equal(dto.Address, customer.Address);
    }

    [Fact]
    public async Task UpdateCustomer_UpdatesOwnedCustomer()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = MakeCustomer(CurrentUserId, "Original Customer");
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);
        var dto = MakeEditDto();

        var result = await controller.UpdateCustomer(customer.Id, dto);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<CustomerDto>>(ok.Value);
        Assert.Equal(ApiResponseCode.Ok, response.Code);
        await database.Context.Entry(customer).ReloadAsync();
        Assert.Equal(dto.Name, customer.Name);
        Assert.Equal(dto.Email, customer.Email);
        Assert.Equal(dto.Phone, customer.Phone);
        Assert.Equal(dto.Address, customer.Address);
    }

    [Fact]
    public async Task UpdateCustomer_RejectsAnotherUsersCustomer()
    {
        await using var database = await TestDatabase.CreateAsync();
        var otherCustomer = MakeCustomer(OtherUserId, "Other Customer");
        database.Context.Customers.Add(otherCustomer);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.UpdateCustomer(otherCustomer.Id, MakeEditDto());

        Assert.IsType<NotFoundObjectResult>(result.Result);
        await database.Context.Entry(otherCustomer).ReloadAsync();
        Assert.Equal("Other Customer", otherCustomer.Name);
    }

    [Fact]
    public async Task DeleteCustomer_RemovesOwnedCustomer()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = MakeCustomer(CurrentUserId, "Customer To Delete");
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.DeleteCustomer(customer.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(ok.Value);
        Assert.Equal(ApiResponseCode.Ok, response.Code);
        Assert.Null(await database.Context.Customers.FindAsync(customer.Id));
    }

    [Fact]
    public async Task DeleteCustomer_RejectsAnotherUsersCustomer()
    {
        await using var database = await TestDatabase.CreateAsync();
        var otherCustomer = MakeCustomer(OtherUserId, "Other Customer");
        database.Context.Customers.Add(otherCustomer);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.DeleteCustomer(otherCustomer.Id);

        Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.NotNull(await database.Context.Customers.FindAsync(otherCustomer.Id));
    }

    [Fact]
    public async Task DeleteCustomer_PreservesInvoiceSnapshotAndClearsCustomerId()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = MakeCustomer(CurrentUserId, "Historical Customer Name");
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        var invoice = MakeInvoice(CurrentUserId, customer.Id);
        database.Context.Invoices.Add(invoice);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.DeleteCustomer(customer.Id);

        Assert.IsType<OkObjectResult>(result.Result);
        var savedInvoice = await database.Context.Invoices.AsNoTracking().SingleAsync(i => i.Id == invoice.Id);
        Assert.Null(savedInvoice.CustomerId);
        Assert.Equal("Historical Customer Name", savedInvoice.CustomerName);
        Assert.Equal("Historical Address", savedInvoice.CustomerAddress);
        Assert.Equal("historical@example.test", savedInvoice.CustomerEmail);
        Assert.Equal("555-0199", savedInvoice.CustomerPhone);
    }

    [Fact]
    public async Task AllActions_ReturnUnauthorizedWhenUserContextFails()
    {
        await using var database = await TestDatabase.CreateAsync();
        var customer = MakeCustomer(CurrentUserId, "Customer");
        database.Context.Customers.Add(customer);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database, new Support.FailingUserContextService());

        Assert.IsType<UnauthorizedObjectResult>((await controller.GetCustomers()).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.GetCustomer(customer.Id)).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.CreateCustomer(MakeEditDto())).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.UpdateCustomer(customer.Id, MakeEditDto())).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.DeleteCustomer(customer.Id)).Result);
    }

}
