using Beesline.BeeSample.Samples;
using Beesline.BeeSample.SharedKernel.Navigation;

namespace Beesline.BeeSample.Web.Areas.Samples;

/// <summary>Sidebar entry and record links of the Samples module (FEATURE_STANDARD §6).</summary>
public sealed class SamplesMenu : INavigationContributor
{
    public const string Area = "Samples";

    /// <summary>Record type for &lt;record-link type="Sample"&gt;, usable from any module's page.</summary>
    public const string SampleRecordType = "Sample";

    public IEnumerable<MenuItem> GetMenuItems() =>
    [
        new MenuItem("Sample Library", "sample", "Samples") { Area = Area, Policy = SamplesPolicies.View, Order = 10 },
        new MenuItem("Requests & Checkouts", "requests", "Requests") { Area = Area, Policy = SamplesPolicies.View, Order = 30 },
        new MenuItem("Locations & Stock", "locations", "Locations") { Area = Area, Policy = SamplesPolicies.View, Order = 40 },
        new MenuItem("Reports", "reports", "Reports") { Area = Area, Policy = SamplesPolicies.Reports, Order = 60 },
    ];

    public IEnumerable<RecordLinkRoute> GetRecordLinks() =>
    [
        new RecordLinkRoute(SampleRecordType, "Samples", "Details", Area),
    ];
}
