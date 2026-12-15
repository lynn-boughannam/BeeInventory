using Beesline.BeeSample.MasterData.Domain;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>
/// What <see cref="ListEntryService"/> needs from the database. Implemented by the Infrastructure DbContext;
/// it exists because Application may not reference Infrastructure (architecture tests).
/// </summary>
internal interface IMasterDataDbContext
{
    DbSet<ChemicalFamily> ChemicalFamilies { get; }

    DbSet<RegulatoryFunction> RegulatoryFunctions { get; }

    DbSet<Supplier> Suppliers { get; }

    DbSet<Function> Functions { get; }

    DbSet<PhysicalForm> PhysicalForms { get; }

    DbSet<Project> Projects { get; }

    /// <summary>The save fails with a concurrency error unless the row still has the version the user read.</summary>
    void ExpectRowVersion(ListEntry entry, byte[] rowVersion);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
