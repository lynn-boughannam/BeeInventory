using Beesline.BeeSample.MasterData.Application.ReferenceLists;
using Beesline.BeeSample.MasterData.Domain;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.MasterData.Infrastructure;

/// <summary>The MasterData module's tables, in the <c>masterdata</c> schema. Only this module writes to them.</summary>
internal sealed class MasterDataDbContext(DbContextOptions<MasterDataDbContext> options) : DbContext(options), IMasterDataDbContext
{
    public const string Schema = "masterdata";

    public DbSet<ChemicalFamily> ChemicalFamilies => Set<ChemicalFamily>();

    public DbSet<RegulatoryFunction> RegulatoryFunctions => Set<RegulatoryFunction>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<Function> Functions => Set<Function>();

    public DbSet<PhysicalForm> PhysicalForms => Set<PhysicalForm>();

    public DbSet<Project> Projects => Set<Project>();

    public void ExpectRowVersion(ListEntry entry, byte[] rowVersion) =>
        Entry(entry).Property(e => e.RowVersion).OriginalValue = rowVersion;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MasterDataDbContext).Assembly);
    }
}
