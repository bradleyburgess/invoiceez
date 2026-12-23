using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Api.IntegrationTests.Support;

public sealed class InvoiceEzWebApplicationFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connectionString,
                ["JWT:Key"] = new string('k', 64),
                ["JWT:Issuer"] = "invoiceez-tests",
                ["JWT:Audience"] = "invoiceez-tests",
                ["AppSettings:AllowRegistration"] = "true",
            });
        });
    }
}
