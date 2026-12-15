namespace Beesline.BeeSample.Web.Areas.Ingredients.Models.Ingredients;

/// <summary>One row of the Ingredient List, formatted for display.</summary>
public sealed record IngredientRowViewModel(
    int Id,
    string Code,
    string InciName,
    string ChemicalFamily,
    string CasNumbers,
    string RegulatoryFunction,
    int UsedInCount,
    bool IsIncomplete,
    bool IsActive);
