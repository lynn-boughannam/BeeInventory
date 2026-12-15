using Beesline.BeeSample.SharedKernel.Auditing;

namespace Beesline.BeeSample.Web.Areas.Ingredients.Models.Ingredients;

/// <summary>An ingredient's Details page. Values are already formatted; null shows "Not recorded".</summary>
public sealed class IngredientDetailsViewModel
{
    public required int Id { get; init; }

    public required string Code { get; init; }

    public required string InciName { get; init; }

    public required bool IsActive { get; init; }

    public required bool IsIncomplete { get; init; }

    // General
    public string? ChemicalFamily { get; init; }

    public string? RegulatoryFunction { get; init; }

    public string? MolecularFormula { get; init; }

    public string? MolecularWeight { get; init; }

    public IReadOnlyList<string> CasNumbers { get; init; } = [];

    public int? YukaRating { get; init; }

    public int? InciBeautyRating { get; init; }

    public int? BeeslineRating { get; init; }

    public string? Comments { get; init; }

    // Regulatory
    public string? EuRegulation { get; init; }

    public string? EuAnnex { get; init; }

    public string? Restriction { get; init; }

    public string? EuOpinion { get; init; }

    public string? ChinaListed { get; init; }

    // Safety
    public string? EndocrineDisruptor { get; init; }

    public string? Cmr { get; init; }

    public string? DermalAbsorption { get; init; }

    public string? Noael { get; init; }

    // Environmental
    public string? Biodegradability { get; init; }

    public string? Pbt { get; init; }

    public string? AquaticToxicity { get; init; }

    public string? HazardStatements { get; init; }

    /// <summary>Related panel: samples that use the ingredient (not links until the Samples module exists).</summary>
    public IReadOnlyList<string> UsedIn { get; init; } = [];

    public required AuditInfo Audit { get; init; }

    /// <summary>The user may edit, deactivate and reactivate (computed by the controller).</summary>
    public bool CanEdit { get; init; }
}
