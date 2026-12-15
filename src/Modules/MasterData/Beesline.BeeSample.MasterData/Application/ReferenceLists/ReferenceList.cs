using System.ComponentModel.DataAnnotations;

namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>
/// The reference lists the Admin maintains on the Reference Lists screen. A new list is one more value here, a
/// table, and one line in each switch below and in ListEntryService.
/// </summary>
public enum ReferenceList
{
    [Display(Name = "Chemical families")]
    ChemicalFamilies = 1,

    [Display(Name = "Regulatory functions")]
    RegulatoryFunctions = 2,

    [Display(Name = "Suppliers")]
    Suppliers = 3,

    [Display(Name = "Functions")]
    Functions = 4,

    [Display(Name = "Physical forms")]
    PhysicalForms = 5,

    [Display(Name = "Projects")]
    Projects = 6,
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
        ReferenceList.Suppliers => "Suppliers",
        ReferenceList.Functions => "Functions",
        ReferenceList.PhysicalForms => "Physical forms",
        ReferenceList.Projects => "Projects",
        _ => throw new ArgumentOutOfRangeException(nameof(list), list, "Unknown reference list."),
    };

    /// <summary>"chemical family", for messages and buttons.</summary>
    public static string Entry(this ReferenceList list) => list switch
    {
        ReferenceList.ChemicalFamilies => "chemical family",
        ReferenceList.RegulatoryFunctions => "regulatory function",
        ReferenceList.Suppliers => "supplier",
        ReferenceList.Functions => "function",
        ReferenceList.PhysicalForms => "physical form",
        ReferenceList.Projects => "project",
        _ => throw new ArgumentOutOfRangeException(nameof(list), list, "Unknown reference list."),
    };
}
