using System.Reflection;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// Environment badge, top border and footer version (LOOK_AND_FEEL §1).
/// DEV (grey) for Development, STAGING (orange) for Staging, nothing on Live.
/// </summary>
public sealed class EnvironmentInfo(IWebHostEnvironment environment, IConfiguration configuration)
{
    public string Name => environment.EnvironmentName;

    public string Version { get; } =
        typeof(EnvironmentInfo).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion.Split('+')[0] ?? "0.0.0";

    /// <summary>Badge text, or null on Live.</summary>
    public string? Badge => environment.IsProduction() ? null : environment.IsStaging() ? "STAGING" : "DEV";

    /// <summary>Class on &lt;body&gt; for the coloured top border, or null on Live.</summary>
    public string? BodyClass => environment.IsProduction() ? null : environment.IsStaging() ? "bee-env-staging" : "bee-env-dev";

    public string? BadgeClass => environment.IsProduction()
        ? null
        : environment.IsStaging() ? "bee-env bee-env-badge-staging" : "bee-env bee-env-badge-dev";

    /// <summary>
    /// Development without an Entra ID app registration: the developer signs in as a test user on
    /// /Dev/SignIn instead (localhost only). Never true on Staging or Live.
    /// </summary>
    public bool UsesTestSignIn => environment.IsDevelopment() && !IsEntraConfigured(configuration);

    /// <summary>Both Entra ID IDs are set, so sign-in goes to Microsoft.</summary>
    public static bool IsEntraConfigured(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return !string.IsNullOrWhiteSpace(configuration["AzureAd:TenantId"])
            && !string.IsNullOrWhiteSpace(configuration["AzureAd:ClientId"]);
    }
}
