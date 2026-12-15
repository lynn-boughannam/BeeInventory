using Beesline.BeeSample.MasterData.Domain;
using Beesline.BeeSample.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.MasterData.Infrastructure;

/// <summary>Invented list entries for a developer's empty local database. Not real Beesline values.</summary>
internal sealed class MasterDataSampleData(MasterDataDbContext db) : IDevSampleData
{
    public static readonly IReadOnlyList<string> ChemicalFamilies =
    [
        "Aromatic esters", "Botanical extracts", "Esters", "Fatty alcohols", "Glycerides",
        "Glycols", "Minerals", "Polyglycerol esters", "Silicones", "Surfactants",
    ];

    public static readonly IReadOnlyList<string> RegulatoryFunctions =
    [
        "Absorbent", "Cleansing", "Emollient", "Emulsifying", "Humectant",
        "Perfuming", "Preservative", "Skin conditioning", "UV filter", "Viscosity controlling",
    ];

    public int Order => 10;

    public async Task<string> AddAsync(CancellationToken ct)
    {
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
        {
            return "MasterData: the database isn't up to date. Run dotnet ef database update --context MasterDataDbContext first.";
        }

        if (await db.ChemicalFamilies.AnyAsync(ct) || await db.RegulatoryFunctions.AnyAsync(ct))
        {
            return "MasterData: lists already have entries, nothing added.";
        }

        db.ChemicalFamilies.AddRange(ChemicalFamilies.Select(name => new ChemicalFamily(name)));
        db.RegulatoryFunctions.AddRange(RegulatoryFunctions.Select(name => new RegulatoryFunction(name)));
        await db.SaveChangesAsync(ct);
        return $"MasterData: added {ChemicalFamilies.Count} chemical families and {RegulatoryFunctions.Count} regulatory functions.";
    }
}
