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

namespace Api.Tests;

public class CustomersControllerTests
{
    private static readonly Guid CurrentUserId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    private static readonly Guid OtherUserId = Guid.Parse("22222222-2222-4222-8222-222222222222");

    private static CustomersController CreateController(TestDatabase database, IUserContextService? userContext = null) =>
        new(
            database.Context,
            userContext ?? new StubUserContextService(CurrentUserId),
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
        var controller = CreateController(database, new FailingUserContextService());

        Assert.IsType<UnauthorizedObjectResult>((await controller.GetCustomers()).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.GetCustomer(customer.Id)).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.CreateCustomer(MakeEditDto())).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.UpdateCustomer(customer.Id, MakeEditDto())).Result);
        Assert.IsType<UnauthorizedObjectResult>((await controller.DeleteCustomer(customer.Id)).Result);
    }

    private sealed class StubUserContextService(Guid userId) : IUserContextService
    {
        public Result<Guid> GetUserId() => Result<Guid>.Success(userId);

        public Task<Result<User>> GetUserAsync() =>
            Task.FromResult(Result<User>.Success(new User { Id = userId }));
    }

    private sealed class FailingUserContextService : IUserContextService
    {
        public Result<Guid> GetUserId() => Result<Guid>.Failure("Unauthorized");

        public Task<Result<User>> GetUserAsync() =>
            Task.FromResult(Result<User>.Failure("Unauthorized"));
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        private TestDatabase(SqliteConnection connection, AppDbContext context)
        {
            _connection = connection;
            Context = context;
        }

        public AppDbContext Context { get; }

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;
            var context = new AppDbContext(options);
            await context.Database.EnsureCreatedAsync();

            context.Users.AddRange(
                new User
                {
                    Id = CurrentUserId,
                    UserName = "current@example.test",
                    NormalizedUserName = "CURRENT@EXAMPLE.TEST",
                    Email = "current@example.test",
                    NormalizedEmail = "CURRENT@EXAMPLE.TEST",
                    FirstName = "Current",
                    LastName = "User",
                },
                new User
                {
                    Id = OtherUserId,
                    UserName = "other@example.test",
                    NormalizedUserName = "OTHER@EXAMPLE.TEST",
                    Email = "other@example.test",
                    NormalizedEmail = "OTHER@EXAMPLE.TEST",
                    FirstName = "Other",
                    LastName = "User",
                }
            );
            await context.SaveChangesAsync();

            return new TestDatabase(connection, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
