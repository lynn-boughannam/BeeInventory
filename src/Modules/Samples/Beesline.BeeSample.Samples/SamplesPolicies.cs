using Beesline.BeeSample.SharedKernel.Security;

namespace Beesline.BeeSample.Samples;

/// <summary>Authorization policies of the Samples module (ARCHITECTURE §7).</summary>
public static class SamplesPolicies
{
    /// <summary>Open the Sample Library and a sample's details. Every signed-in user (decision D10, recommended).</summary>
    public const string View = "Samples.View";

    /// <summary>Add, edit, discard, restore and delete samples. The Admin (and the sample keeper role) only.</summary>
    public const string Manage = "Samples.Manage";

    /// <summary>Request pieces and cancel one's own requests. Formulators only (request rule 1).</summary>
    public const string Request = "Samples.Request";

    /// <summary>Open the reports. The Admin only; discarded samples are left out of every report.</summary>
    public const string Reports = "Samples.Reports";

    internal static IEnumerable<PolicyDefinition> All =>
    [
        new(View, []),
        new(Manage, [AppRoles.Admin, AppRoles.SamplesKeeper]),
        new(Request, [AppRoles.Formulator]),
        new(Reports, [AppRoles.Admin]),
    ];
}
