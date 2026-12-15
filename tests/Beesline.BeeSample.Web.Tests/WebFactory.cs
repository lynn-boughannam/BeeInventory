using System.Net;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>
/// The real Web host in memory, with no database. Entra ID gets dummy, non-secret IDs unless a test
/// checks the "not configured" path. <see cref="RemoteIp"/> sets where the request seems to come from.
/// <see cref="SignedInAs"/> signs every request in as one of the <see cref="TestUsers"/>.
/// </summary>
public sealed partial class WebFactory : WebApplicationFactory<Program>
{
    public string EnvironmentName { get; init; } = "Development";

    public bool EntraConfigured { get; init; } = true;

    public IPAddress? RemoteIp { get; init; } = IPAddress.Loopback;

    /// <summary>Key of a <see cref="TestUsers"/> entry ("admin", "formulator"), or null for no sign-in.</summary>
    public string? SignedInAs { get; init; }

    /// <summary>Replaces services for one test, for example a module service with an in-memory stand-in.</summary>
    public Action<IServiceCollection>? TestServices { get; init; }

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

        // Page tests need no database: in Development the Ingredients module serves its invented data. The
        // database service is tested in IntegrationTests. (Other environments refuse invented data.)
        if (EnvironmentName == "Development")
        {
            builder.UseSetting("Modules:Ingredients:UseFakeData", "true");
        }
        builder.UseSetting("AzureAd:TenantId", EntraConfigured ? "00000000-0000-0000-0000-000000000001" : string.Empty);
        builder.UseSetting("AzureAd:ClientId", EntraConfigured ? "00000000-0000-0000-0000-000000000002" : string.Empty);
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter>(new RemoteIpStartupFilter(RemoteIp)));
        if (TestServices is not null)
        {
            builder.ConfigureTestServices(TestServices);
        }

        if (SignedInAs is not null)
        {
            var user = TestUsers.Find(SignedInAs) ?? throw new ArgumentException($"No test user '{SignedInAs}'.");
            builder.ConfigureTestServices(services => services
                .AddAuthentication(options =>
                {
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    options.DefaultForbidScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<TestAuthOptions, TestAuthHandler>(TestAuthHandler.SchemeName, options => options.User = user));
        }
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();

    private sealed class TestAuthOptions : AuthenticationSchemeOptions
    {
        public TestUser? User { get; set; }
    }

    /// <summary>Signs every request in as the chosen test user.</summary>
    private sealed class TestAuthHandler(IOptionsMonitor<TestAuthOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<TestAuthOptions>(options, logger, encoder)
    {
        public const string SchemeName = "Test";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(Options.User is { } user
                ? AuthenticateResult.Success(new AuthenticationTicket(user.ToPrincipal(), SchemeName))
                : AuthenticateResult.NoResult());
    }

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
