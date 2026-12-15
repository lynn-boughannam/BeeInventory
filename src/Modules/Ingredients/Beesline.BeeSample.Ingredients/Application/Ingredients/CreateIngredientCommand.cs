using Beesline.BeeSample.Ingredients.Domain;

namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>Add an ingredient. The code is assigned on save and never typed (ingredient rule 2).</summary>
public sealed record CreateIngredientCommand : IngredientFields;

/// <summary>The editable fields, shared by <see cref="CreateIngredientCommand"/> and <see cref="UpdateIngredientCommand"/>.</summary>
public abstract record IngredientFields
{
    public required string InciName { get; init; }

    public int? ChemicalFamilyId { get; init; }

    public int? RegulatoryFunctionId { get; init; }

    public string? MolecularFormula { get; init; }

    public decimal? MolecularWeight { get; init; }

    public IReadOnlyList<string> CasNumbers { get; init; } = [];

    public YesNoAnswer? EuRegulation { get; init; }

    public string? EuAnnex { get; init; }

    public string? Restriction { get; init; }

    public string? EuOpinion { get; init; }

    public YesNoAnswer? ChinaListed { get; init; }

    public DossierAnswer? EndocrineDisruptor { get; init; }

    public DossierAnswer? Cmr { get; init; }

    public string? DermalAbsorption { get; init; }

    public decimal? Noael { get; init; }

    public Biodegradability? Biodegradability { get; init; }

    public YesNoAnswer? Pbt { get; init; }

    public YesNoAnswer? AquaticToxicity { get; init; }

    public string? HazardStatements { get; init; }

    public int? YukaRating { get; init; }

    public int? InciBeautyRating { get; init; }

    public int? BeeslineRating { get; init; }

    public string? Comments { get; init; }
}
