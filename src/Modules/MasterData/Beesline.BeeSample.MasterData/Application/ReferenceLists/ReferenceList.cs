using System.ComponentModel.DataAnnotations;

namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>
/// The reference lists the Admin maintains on the Reference Lists screen. Supplier, Function, Physical form and
/// Project are added here as their tables arrive.
/// </summary>
public enum ReferenceList
{
    [Display(Name = "Chemical families")]
    ChemicalFamilies = 1,

    [Display(Name = "Regulatory functions")]
    RegulatoryFunctions = 2,
}

public static class ReferenceListNames
{
    /// <summary>The list every screen opens on when none is chosen.</summary>
    public const ReferenceList Default = ReferenceList.ChemicalFamilies;

    /// <summary>"Chemical families", for titles and filters.</summary>
    public static string Title(this ReferenceList list) => list switch
    {
        ReferenceList.ChemicalFamilies => "Chemical families",
        ReferenceList.RegulatoryFunctions => "Regulatory functions",
        _ => throw new ArgumentOutOfRangeException(nameof(list), list, "Unknown reference list."),
    };

    /// <summary>"chemical family", for messages and buttons.</summary>
    public static string Entry(this ReferenceList list) => list switch
    {
        ReferenceList.ChemicalFamilies => "chemical family",
        ReferenceList.RegulatoryFunctions => "regulatory function",
        _ => throw new ArgumentOutOfRangeException(nameof(list), list, "Unknown reference list."),
    };
}
