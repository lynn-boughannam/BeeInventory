namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>Save changes to an ingredient. <see cref="RowVersion"/> is the value read when the form opened.</summary>
public sealed record UpdateIngredientCommand : IngredientFields
{
    public required int Id { get; init; }

    public required byte[] RowVersion { get; init; }
}
