using Beesline.BeeSample.SharedKernel.Security;

namespace Beesline.BeeSample.MasterData;

/// <summary>Authorization policies of the MasterData module (ARCHITECTURE §7).</summary>
public static class MasterDataPolicies
{
    /// <summary>Open and maintain the reference lists. Admin only, per the requirements.</summary>
    public const string ManageLists = "MasterData.ManageLists";

    internal static IEnumerable<PolicyDefinition> All =>
    [
        new(ManageLists, [AppRoles.Admin]),
    ];
}
