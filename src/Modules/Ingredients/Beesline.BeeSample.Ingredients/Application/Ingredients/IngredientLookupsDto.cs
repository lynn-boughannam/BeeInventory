namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>Pick-list options for the ingredient form. Only active list entries can be chosen.</summary>
public sealed record IngredientLookupsDto(
    IReadOnlyList<LookupItemDto> ChemicalFamilies,
    IReadOnlyList<LookupItemDto> RegulatoryFunctions);

public sealed record LookupItemDto(int Id, string Name);
