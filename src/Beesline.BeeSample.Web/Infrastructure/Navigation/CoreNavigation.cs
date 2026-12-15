using Beesline.BeeSample.SharedKernel.Navigation;

namespace Beesline.BeeSample.Web.Infrastructure.Navigation;

/// <summary>Entries owned by the Web host itself.</summary>
public sealed class CoreNavigation : INavigationContributor
{
    public IEnumerable<MenuItem> GetMenuItems() => [new MenuItem("Dashboard", "dashboard", "Home")];

    public IEnumerable<RecordLinkRoute> GetRecordLinks() => [];
}

/// <summary>Developer pages. Registered in Development only.</summary>
public sealed class DevNavigation : INavigationContributor
{
    public const string DemoSampleType = "DemoSample";

    public IEnumerable<MenuItem> GetMenuItems() =>
    [
        new MenuItem("UI Kit", "kit", "Dev")
        {
            Action = "UiKit",
            Group = "Developer",
            GroupIcon = "code",
            Section = MenuSection.Admin,
            Order = 1000,
        },
        new MenuItem("Sample data", "inventory", "DevSampleData")
        {
            Group = "Developer",
            GroupIcon = "code",
            Section = MenuSection.Admin,
            Order = 1010,
        },
    ];

    public IEnumerable<RecordLinkRoute> GetRecordLinks() => [new RecordLinkRoute(DemoSampleType, "Dev", "Sample")];
}
