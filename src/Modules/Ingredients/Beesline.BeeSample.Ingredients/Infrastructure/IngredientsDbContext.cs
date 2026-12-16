using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.Ingredients.Domain;
using Beesline.BeeSample.Ingredients.Infrastructure.References;
using Beesline.BeeSample.SharedKernel.Auditing;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.Ingredients.Infrastructure;

/// <summary>
/// The Ingredients module's tables, in the <c>ingredients</c> schema. Only this module writes to them.
/// MasterData lists are mapped read-only (<see cref="References"/>) and left out of this module's migrations.
/// </summary>
internal sealed class IngredientsDbContext(DbContextOptions<IngredientsDbContext> options) : DbContext(options), IIngredientsDbContext
{
    public const string Schema = "ingredients";

    /// <summary>Numbers behind the INCI codes. A sequence never hands out a number twice (rule 2).</summary>
    public const string CodeSequence = "IngredientCodeNumbers";

    public DbSet<Ingredient> Ingredients => Set<Ingredient>();

    public IQueryable<ReferenceEntry> ChemicalFamilies => Set<ChemicalFamilyRef>()
        .AsNoTracking()
        .Select(f => new ReferenceEntry { Id = f.Id, Name = f.Name, IsActive = f.IsActive });

    public IQueryable<ReferenceEntry> RegulatoryFunctions => Set<RegulatoryFunctionRef>()
        .AsNoTracking()
        .Select(f => new ReferenceEntry { Id = f.Id, Name = f.Name, IsActive = f.IsActive });

    public void ExpectRowVersion(Ingredient ingredient, byte[] rowVersion) =>
        Entry(ingredient).Property(i => i.RowVersion).OriginalValue = rowVersion;

    public void MarkChanged(Ingredient ingredient)
    {
        var entry = Entry(ingredient);
        if (entry.State == EntityState.Unchanged)
        {
            // Any one property makes the row an UPDATE; the audit interceptor then fills ModifiedAtUtc/ModifiedBy.
            entry.Property(nameof(IAuditable.ModifiedAtUtc)).IsModified = true;
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasSequence<int>(CodeSequence).StartsAt(1).IncrementsBy(1);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IngredientsDbContext).Assembly);
    }
}
