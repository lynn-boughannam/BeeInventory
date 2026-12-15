using Beesline.BeeSample.MasterData.Domain;
using Beesline.BeeSample.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Beesline.BeeSample.MasterData.Infrastructure.Configurations;

/// <summary>The same columns and unique name index for every reference list table.</summary>
internal abstract class ListEntryConfiguration<T>(string table) : IEntityTypeConfiguration<T>
    where T : ListEntry
{
    public void Configure(EntityTypeBuilder<T> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable(table);
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).HasMaxLength(ListEntry.MaxNameLength).IsRequired();
        builder.Property(e => e.NameKey).HasMaxLength(ListEntry.MaxNameLength).IsRequired();
        builder.HasIndex(e => e.NameKey).IsUnique();
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasAuditColumns();
    }
}

internal sealed class ChemicalFamilyConfiguration() : ListEntryConfiguration<ChemicalFamily>("ChemicalFamilies");

internal sealed class RegulatoryFunctionConfiguration() : ListEntryConfiguration<RegulatoryFunction>("RegulatoryFunctions");

internal sealed class SupplierConfiguration() : ListEntryConfiguration<Supplier>("Suppliers");

internal sealed class FunctionConfiguration() : ListEntryConfiguration<Function>("Functions");

internal sealed class PhysicalFormConfiguration() : ListEntryConfiguration<PhysicalForm>("PhysicalForms");

internal sealed class ProjectConfiguration() : ListEntryConfiguration<Project>("Projects");
