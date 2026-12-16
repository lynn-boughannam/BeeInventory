using Beesline.BeeSample.Ingredients.Infrastructure.References;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Beesline.BeeSample.Ingredients.Infrastructure.Configurations;

/// <summary>
/// MasterData's tables, mapped for reading and for foreign keys only. Excluded from this module's migrations:
/// MasterData creates and changes them, and its migrations run first.
/// </summary>
internal sealed class ChemicalFamilyRefConfiguration : IEntityTypeConfiguration<ChemicalFamilyRef>
{
    public void Configure(EntityTypeBuilder<ChemicalFamilyRef> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("ChemicalFamilies", ReferenceTables.MasterDataSchema, t => t.ExcludeFromMigrations());
        builder.HasKey(e => e.Id);
    }
}

internal sealed class RegulatoryFunctionRefConfiguration : IEntityTypeConfiguration<RegulatoryFunctionRef>
{
    public void Configure(EntityTypeBuilder<RegulatoryFunctionRef> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("RegulatoryFunctions", ReferenceTables.MasterDataSchema, t => t.ExcludeFromMigrations());
        builder.HasKey(e => e.Id);
    }
}

internal static class ReferenceTables
{
    /// <summary>MasterData's schema. Its internals can't be referenced, so the name is repeated here.</summary>
    public const string MasterDataSchema = "masterdata";
}
