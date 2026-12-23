using Api.Controllers;
using Api.DTOs;
using Api.DTOs.Business;
using Api.Services;
using Logic.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests;

public class BusinessesControllerTests
{
    private static BusinessesController CreateController(
        Support.TestDatabase database,
        IUserContextService? userContext = null
    ) => new(
        database.Context,
        userContext ?? new Support.StubUserContextService(Support.TestDatabase.CurrentUserId),
        NullLogger<BusinessesController>.Instance
    );

    [Fact]
    public async Task GetBusinesses_ReturnsOnlyCurrentUsersBusinesses()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        database.Context.Businesses.AddRange(
            Support.TestData.CreateBusiness(Support.TestDatabase.CurrentUserId, "Current Business"),
            Support.TestData.CreateBusiness(Support.TestDatabase.OtherUserId, "Other Business")
        );
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.GetBusinesses();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<BusinessesResponseDto>>(ok.Value);
        var business = Assert.Single(response.Data!.Businesses);
        Assert.Equal("Current Business", business.Name);
    }

    [Fact]
    public async Task GetBusiness_ReturnsOwnedBusinessWithMappedFields()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var business = Support.TestData.CreateBusiness(
            Support.TestDatabase.CurrentUserId,
            "Mapped Business",
            CurrencyCode.EUR
        );
        database.Context.Businesses.Add(business);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.GetBusiness(business.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<BusinessDto>>(ok.Value);
        var dto = response.Data!;
        Assert.Equal(business.Id, dto.Id);
        Assert.Equal(business.Name, dto.Name);
        Assert.Equal(business.Tagline, dto.Tagline);
        Assert.Equal(business.Address, dto.Address);
        Assert.Equal(business.Email, dto.Email);
        Assert.Equal(business.Phone, dto.Phone);
        Assert.Equal(business.Website, dto.Website);
        Assert.Equal(CurrencyCode.EUR, dto.DefaultCurrency);
        Assert.Equal(business.DefaultPaymentInstructions, dto.DefaultPaymentInstructions);
    }

    [Fact]
    public async Task GetBusiness_ForMissingOrOtherUsersBusiness_ReturnsNotFound()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var otherBusiness = Support.TestData.CreateBusiness(Support.TestDatabase.OtherUserId);
        database.Context.Businesses.Add(otherBusiness);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        Assert.IsType<NotFoundObjectResult>((await controller.GetBusiness(otherBusiness.Id)).Result);
        Assert.IsType<NotFoundObjectResult>((await controller.GetBusiness(Guid.NewGuid())).Result);
    }

    [Fact]
    public async Task CreateBusiness_PersistsEveryFieldForCurrentUser()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var controller = CreateController(database);
        var dto = Support.TestData.CreateBusinessEditDto();

        var result = await controller.CreateBusiness(dto);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponse<BusinessDto>>(created.Value);
        Assert.Equal(nameof(BusinessesController.GetBusiness), created.ActionName);
        Assert.Equal(response.Data!.Id, created.RouteValues!["id"]);

        var business = await database.Context.Businesses.SingleAsync();
        Assert.Equal(Support.TestDatabase.CurrentUserId, business.UserId);
        Assert.Equal(dto.Name, business.Name);
        Assert.Equal(dto.Tagline, business.Tagline);
        Assert.Equal(dto.Address, business.Address);
        Assert.Equal(dto.Email, business.Email);
        Assert.Equal(dto.Phone, business.Phone);
        Assert.Equal(dto.Website, business.Website);
        Assert.Equal(dto.DefaultCurrency, business.DefaultCurrency);
        Assert.Equal(dto.DefaultPaymentInstructions, business.DefaultPaymentInstructions);
    }

    [Fact]
    public async Task UpdateBusiness_UpdatesEveryEditableField()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var business = Support.TestData.CreateBusiness(Support.TestDatabase.CurrentUserId, "Original");
        database.Context.Businesses.Add(business);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);
        var dto = Support.TestData.CreateBusinessEditDto("Updated", CurrencyCode.USD);

        var result = await controller.UpdateBusiness(business.Id, dto);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<BusinessDto>>(ok.Value);
        Assert.Equal(ApiResponseCode.Ok, response.Code);
        await database.Context.Entry(business).ReloadAsync();
        Assert.Equal(dto.Name, business.Name);
        Assert.Equal(dto.Tagline, business.Tagline);
        Assert.Equal(dto.Address, business.Address);
        Assert.Equal(dto.Email, business.Email);
        Assert.Equal(dto.Phone, business.Phone);
        Assert.Equal(dto.Website, business.Website);
        Assert.Equal(dto.DefaultCurrency, business.DefaultCurrency);
        Assert.Equal(dto.DefaultPaymentInstructions, business.DefaultPaymentInstructions);
    }

    [Fact]
    public async Task UpdateBusiness_ForOtherUsersBusiness_ReturnsNotFoundAndLeavesItUnchanged()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var business = Support.TestData.CreateBusiness(Support.TestDatabase.OtherUserId, "Other Original");
        database.Context.Businesses.Add(business);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.UpdateBusiness(business.Id, Support.TestData.CreateBusinessEditDto("Changed"));

        Assert.IsType<NotFoundObjectResult>(result.Result);
        await database.Context.Entry(business).ReloadAsync();
        Assert.Equal("Other Original", business.Name);
    }

    [Fact]
    public async Task DeleteBusiness_RemovesOwnedBusiness()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var business = Support.TestData.CreateBusiness(Support.TestDatabase.CurrentUserId);
        database.Context.Businesses.Add(business);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.DeleteBusiness(business.Id);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Null(await database.Context.Businesses.FindAsync(business.Id));
    }

    [Fact]
    public async Task DeleteBusiness_ForOtherUsersBusiness_ReturnsNotFoundAndPreservesIt()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var business = Support.TestData.CreateBusiness(Support.TestDatabase.OtherUserId);
        database.Context.Businesses.Add(business);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.DeleteBusiness(business.Id);

        Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.NotNull(await database.Context.Businesses.FindAsync(business.Id));
    }

    [Fact]
    public async Task DeleteBusiness_ClearsInvoiceBusinessIdAndPreservesSnapshots()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var business = Support.TestData.CreateBusiness(
            Support.TestDatabase.CurrentUserId,
            "Historical Business"
        );
        database.Context.Businesses.Add(business);
        await database.Context.SaveChangesAsync();
        var invoice = Support.TestData.CreateInvoice(Support.TestDatabase.CurrentUserId, business);
        invoice.BusinessName = "Historical Business";
        invoice.BusinessTagline = "Historical Tagline";
        invoice.BusinessAddress = "Historical Address";
        invoice.BusinessEmail = "historical@business.test";
        invoice.BusinessPhone = "555-9999";
        invoice.BusinessWebsite = "https://historical.test";
        database.Context.Invoices.Add(invoice);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database);

        var result = await controller.DeleteBusiness(business.Id);

        Assert.IsType<OkObjectResult>(result.Result);
        var saved = await database.Context.Invoices.AsNoTracking().SingleAsync(i => i.Id == invoice.Id);
        Assert.Null(saved.BusinessId);
        Assert.Equal("Historical Business", saved.BusinessName);
        Assert.Equal("Historical Tagline", saved.BusinessTagline);
        Assert.Equal("Historical Address", saved.BusinessAddress);
        Assert.Equal("historical@business.test", saved.BusinessEmail);
        Assert.Equal("555-9999", saved.BusinessPhone);
        Assert.Equal("https://historical.test", saved.BusinessWebsite);
    }

    [Fact]
    public async Task GetUpdateAndDelete_WithFailedUserContext_ReturnUnauthorizedAndDoNotWrite()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var business = Support.TestData.CreateBusiness(Support.TestDatabase.CurrentUserId, "Original");
        database.Context.Businesses.Add(business);
        await database.Context.SaveChangesAsync();
        var controller = CreateController(database, new Support.FailingUserContextService());

        Assert.IsType<UnauthorizedObjectResult>((await controller.GetBusiness(business.Id)).Result);
        Assert.IsType<UnauthorizedObjectResult>(
            (await controller.UpdateBusiness(business.Id, Support.TestData.CreateBusinessEditDto("Changed"))).Result
        );
        Assert.IsType<UnauthorizedObjectResult>((await controller.DeleteBusiness(business.Id)).Result);

        await database.Context.Entry(business).ReloadAsync();
        Assert.Equal("Original", business.Name);
    }

    [Fact]
    public async Task ListAndCreate_WithFailedUserContext_ReturnNotFound()
    {
        await using var database = await Support.TestDatabase.CreateAsync();
        var controller = CreateController(database, new Support.FailingUserContextService());

        Assert.IsType<NotFoundObjectResult>((await controller.GetBusinesses()).Result);
        Assert.IsType<NotFoundObjectResult>(
            (await controller.CreateBusiness(Support.TestData.CreateBusinessEditDto())).Result
        );
        Assert.Empty(await database.Context.Businesses.ToListAsync());
    }
}
