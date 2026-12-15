using Beesline.BeeSample.MasterData.Domain;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.MasterData.Infrastructure;

/// <summary>The MasterData module's tables, in the <c>masterdata</c> schema. Only this module writes to them.</summary>
internal sealed class MasterDataDbContext(DbContextOptions<MasterDataDbContext> options) : DbContext(options)
{
    public const string Schema = "masterdata";

    public DbSet<ChemicalFamily> ChemicalFamilies => Set<ChemicalFamily>();

    public DbSet<RegulatoryFunction> RegulatoryFunctions => Set<RegulatoryFunction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MasterDataDbContext).Assembly);
    }
}
