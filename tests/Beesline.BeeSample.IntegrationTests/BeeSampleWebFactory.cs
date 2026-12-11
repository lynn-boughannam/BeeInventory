using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Beesline.BeeSample.IntegrationTests;

/// <summary>
/// Runs the real Web host in memory. Entra ID gets dummy, non-secret IDs so the sign-in handler can be
/// configured; no test signs in. The database is the LocalDB one checked by <see cref="LocalDatabase"/>.
/// </summary>
public sealed class BeeSampleWebFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["AzureAd:TenantId"] = "00000000-0000-0000-0000-000000000001",
                ["AzureAd:ClientId"] = "00000000-0000-0000-0000-000000000002",
                ["ConnectionStrings:BeeSample"] = LocalDatabase.ConnectionString,
            }));
    }
}
