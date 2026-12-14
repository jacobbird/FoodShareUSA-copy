using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace FoodShareUSA.Tests;

public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string databasePath = Path.Combine(Path.GetTempPath(), $"FoodShareUSA-tests-{Guid.NewGuid():N}.db");

    public ApiWebApplicationFactory()
    {
        // Program.cs reads the signing key while building the host, before ConfigureWebHost overrides apply.
        Environment.SetEnvironmentVariable(
            "Auth__SigningKey",
            Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Orders"] = $"Data Source={databasePath};Pooling=False"
            }));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(databasePath))
        {
            File.Delete(databasePath);
        }
    }
}
