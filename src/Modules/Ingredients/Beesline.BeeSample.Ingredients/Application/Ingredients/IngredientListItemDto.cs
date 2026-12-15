namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>One row of the Ingredient List.</summary>
public sealed record IngredientListItemDto(
    int Id,
    string Code,
    string InciName,
    string? ChemicalFamily,
    IReadOnlyList<string> CasNumbers,
    string? RegulatoryFunction,
    int UsedInCount,
    bool IsIncomplete,
    bool IsActive);
