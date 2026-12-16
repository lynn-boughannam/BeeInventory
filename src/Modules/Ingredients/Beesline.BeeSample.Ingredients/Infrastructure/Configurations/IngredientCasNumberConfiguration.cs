using Beesline.BeeSample.Ingredients.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Beesline.BeeSample.Ingredients.Infrastructure.Configurations;

/// <summary><c>ingredients.IngredientCasNumbers</c>: temporal like its ingredient, so removed numbers stay in the history.</summary>
internal sealed class IngredientCasNumberConfiguration : IEntityTypeConfiguration<IngredientCasNumber>
{
    public void Configure(EntityTypeBuilder<IngredientCasNumber> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("IngredientCasNumbers", t => t.IsTemporal(h => h.UseHistoryTable("IngredientCasNumbersHistory")));
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Number).HasMaxLength(IngredientCasNumber.MaxLength).IsRequired();

        // Rule 3: no duplicates on one ingredient. Searching by CAS number scans; the table stays small.
        builder.HasIndex("IngredientId", nameof(IngredientCasNumber.Number)).IsUnique();
    }
}
