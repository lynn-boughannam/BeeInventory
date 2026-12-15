using Beesline.BeeSample.MasterData.Domain;
using Beesline.BeeSample.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.MasterData.Infrastructure;

/// <summary>
/// Invented list entries for a developer's local database. Not real Beesline values or suppliers. Each list is
/// filled only while it is empty, so a list added later is filled in a database that already has the others.
/// </summary>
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

    public static readonly IReadOnlyList<string> Suppliers =
    [
        "Bluefen Chemicals", "Halcyon Aromatics", "Meridian Extracts", "Northwind Botanicals", "Orchard & Pine",
        "Saltmarsh Labs",
    ];

    public static readonly IReadOnlyList<string> Functions =
    [
        "Emollient", "Emulsifier", "Fixative", "Fragrance", "Humectant", "Preservative", "Thickener",
    ];

    public static readonly IReadOnlyList<string> PhysicalForms =
    [
        "Flakes", "Liquid", "Paste", "Pellets", "Powder", "Solid", "Wax",
    ];

    public static readonly IReadOnlyList<string> Projects =
    [
        "Core Range", "Night Garden", "Spring Mist",
    ];

    public int Order => 10;

    public async Task<string> AddAsync(CancellationToken ct)
    {
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
        {
            return "MasterData: the database isn't up to date. Run dotnet ef database update --context MasterDataDbContext first.";
        }

        List<string> added = [];
        await FillAsync(db.ChemicalFamilies, ChemicalFamilies, name => new ChemicalFamily(name), "chemical families", added, ct);
        await FillAsync(db.RegulatoryFunctions, RegulatoryFunctions, name => new RegulatoryFunction(name), "regulatory functions", added, ct);
        await FillAsync(db.Suppliers, Suppliers, name => new Supplier(name), "suppliers", added, ct);
        await FillAsync(db.Functions, Functions, name => new Function(name), "functions", added, ct);
        await FillAsync(db.PhysicalForms, PhysicalForms, name => new PhysicalForm(name), "physical forms", added, ct);
        await FillAsync(db.Projects, Projects, name => new Project(name), "projects", added, ct);

        if (added.Count == 0)
        {
            return "MasterData: lists already have entries, nothing added.";
        }

        await db.SaveChangesAsync(ct);
        return $"MasterData: added {string.Join(", ", added)}.";
    }

    private static async Task FillAsync<T>(
        DbSet<T> table, IReadOnlyList<string> names, Func<string, T> create, string label, List<string> added, CancellationToken ct)
        where T : ListEntry
    {
        if (await table.AnyAsync(ct))
        {
            return;
        }

        table.AddRange(names.Select(create));
        added.Add($"{names.Count} {label}");
    }
}
