using System.Reflection;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// Environment badge, top border and footer version (LOOK_AND_FEEL §1).
/// DEV (grey) for Development, STAGING (orange) for Staging, nothing on Live.
/// </summary>
public sealed class EnvironmentInfo(IWebHostEnvironment environment)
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
}
