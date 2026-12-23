using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Api.IntegrationTests.Support;

[Collection(PostgreSqlCollection.Name)]
public abstract class PostgreSqlIntegrationTestBase : IAsyncLifetime
{
    private readonly PostgreSqlContainerFixture _postgres;
    private string _databaseName = null!;

    protected PostgreSqlIntegrationTestBase(PostgreSqlContainerFixture postgres)
    {
        _postgres = postgres;
    }

    public InvoiceEzWebApplicationFactory Factory { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _databaseName = $"invoiceez_{Guid.NewGuid():N}";
        var connectionString = await _postgres.CreateDatabaseAsync(_databaseName);
        Factory = new InvoiceEzWebApplicationFactory(connectionString);
        Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });
        await Client.GetAsync("/api/ping");
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
        await _postgres.DropDatabaseAsync(_databaseName);
    }

    public HttpClient CreateClient() =>
        Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });

    public HttpClient CreateAuthorizedClient(string accessToken)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    protected AsyncServiceScope CreateScope() => Factory.Services.CreateAsyncScope();
}
