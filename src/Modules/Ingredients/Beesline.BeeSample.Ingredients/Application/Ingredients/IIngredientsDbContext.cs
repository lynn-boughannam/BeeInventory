using Beesline.BeeSample.Ingredients.Domain;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>
/// What <see cref="IngredientService"/> needs from the database. Implemented by the Infrastructure DbContext;
/// it exists because Application may not reference Infrastructure (architecture tests).
/// </summary>
internal interface IIngredientsDbContext
{
    DbSet<Ingredient> Ingredients { get; }

    /// <summary>MasterData chemical families, read-only.</summary>
    IQueryable<ReferenceEntry> ChemicalFamilies { get; }

    /// <summary>MasterData regulatory functions, read-only.</summary>
    IQueryable<ReferenceEntry> RegulatoryFunctions { get; }

    /// <summary>The save fails with a concurrency error unless the row still has the version the user read.</summary>
    void ExpectRowVersion(Ingredient ingredient, byte[] rowVersion);

    /// <summary>Saves the ingredient row even when only its CAS numbers changed: audit, history and concurrency check.</summary>
    void MarkChanged(Ingredient ingredient);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>An entry of another module's reference list, as the Ingredients module reads it.</summary>
internal sealed class ReferenceEntry
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsActive { get; init; }
}
