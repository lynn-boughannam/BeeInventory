using Beesline.BeeSample.MasterData;
using Beesline.BeeSample.SharedKernel.Navigation;

namespace Beesline.BeeSample.Web.Areas.MasterData;

/// <summary>Sidebar entries of the MasterData module (FEATURE_STANDARD §6).</summary>
public sealed class MasterDataMenu : INavigationContributor
{
    public const string Area = "MasterData";

    public IEnumerable<MenuItem> GetMenuItems() =>
    [
        new MenuItem("Reference Lists", "kit", "ReferenceLists")
        {
            Area = Area,
            Policy = MasterDataPolicies.ManageLists,
            Group = "System Settings",
            GroupIcon = "settings",
            Section = MenuSection.Admin,
            Order = 900,
        },
    ];

    /// <summary>List entries have no Details page, so nothing links to them by code.</summary>
    public IEnumerable<RecordLinkRoute> GetRecordLinks() => [];
}
