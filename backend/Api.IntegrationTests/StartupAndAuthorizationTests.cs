using System.Net;
using System.Text.Json;
using Api.DTOs;
using Api.DTOs.Auth;
using Api.DTOs.Business;
using Api.IntegrationTests.Support;
using Logic.Database;
using Logic.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests;

public class StartupAndAuthorizationTests(PostgreSqlContainerFixture postgres)
    : PostgreSqlIntegrationTestBase(postgres)
{
    [Fact]
    public async Task Startup_AppliesAllMigrationsAndServesRequests()
    {
        var response = await Client.GetAsync("/api/ping");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var scope = CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await database.Database.CanConnectAsync());
        Assert.Empty(await database.Database.GetPendingMigrationsAsync());
    }

    [Theory]
    [InlineData("/api/customers")]
    [InlineData("/api/businesses")]
    [InlineData("/api/invoices/for-me")]
    [InlineData("/api/account")]
    [InlineData("/api/currency")]
    public async Task ProtectedEndpoints_WithoutToken_ReturnUnauthorized(string path)
    {
        var response = await Client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvalidRegistration_ReturnsValidationErrorApiResponse()
    {
        var response = await Client.PostJsonAsync(
            "/api/auth/register",
            new
            {
                email = "not-an-email",
                password = "weak",
                confirmPassword = "different",
                firstName = "Test",
                lastName = "User",
            }
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.ReadApiAsync<AuthResponseDto>();
        Assert.Equal(ApiResponseCode.ValidationError, body.Code);
        Assert.NotNull(body.FormErrors);
        Assert.Contains("email", body.FormErrors!.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("password", body.FormErrors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task JsonEnumSerialization_UsesStringValues()
    {
        using var authorizedClient = await this.CreateAuthorizedClientAsync();

        var response = await authorizedClient.PostJsonAsync(
            "/api/businesses",
            new BusinessEditDto
            {
                Name = "Enum Business",
                Address = "1 Main Road",
                Email = "enum@example.test",
                Phone = "555-0101",
                DefaultCurrency = CurrencyCode.ZAR,
            }
        );

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        Assert.Equal("ZAR", document.RootElement.GetProperty("data").GetProperty("defaultCurrency").GetString());
    }
}
