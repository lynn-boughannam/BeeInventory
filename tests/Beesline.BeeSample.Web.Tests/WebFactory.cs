using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>
/// The real Web host in memory, with no database. Entra ID gets dummy, non-secret IDs unless a test
/// checks the "not configured" path. <see cref="RemoteIp"/> sets where the request seems to come from.
/// </summary>
public sealed partial class WebFactory : WebApplicationFactory<Program>
{
    public string EnvironmentName { get; init; } = "Development";

    public bool EntraConfigured { get; init; } = true;

    public IPAddress? RemoteIp { get; init; } = IPAddress.Loopback;

    public HttpClient CreateNonRedirectingClient() => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>The antiforgery token from a rendered page, for posting forms.</summary>
    public static string AntiforgeryToken(string html)
    {
        var match = TokenPattern().Match(html);
        match.Success.ShouldBeTrue("The page has no antiforgery token.");
        return match.Groups[1].Value;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.UseSetting("AzureAd:TenantId", EntraConfigured ? "00000000-0000-0000-0000-000000000001" : string.Empty);
        builder.UseSetting("AzureAd:ClientId", EntraConfigured ? "00000000-0000-0000-0000-000000000002" : string.Empty);
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter>(new RemoteIpStartupFilter(RemoteIp)));
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();

    private sealed class RemoteIpStartupFilter(IPAddress? remoteIp) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = remoteIp;
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
