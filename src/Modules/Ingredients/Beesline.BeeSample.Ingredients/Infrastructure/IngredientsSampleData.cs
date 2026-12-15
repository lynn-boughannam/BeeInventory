using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.Ingredients.Domain;
using Beesline.BeeSample.Ingredients.Infrastructure.References;
using Beesline.BeeSample.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.Ingredients.Infrastructure;

/// <summary>
/// The prototype's invented ingredients, for a developer's empty local database. Runs after MasterData, whose
/// chemical families and regulatory functions they use (matched by name). Not real Beesline data.
/// </summary>
internal sealed class IngredientsSampleData(IngredientsDbContext db) : IDevSampleData
{
    public int Order => 20;

    public async Task<string> AddAsync(CancellationToken ct)
    {
        if ((await db.Database.GetPendingMigrationsAsync(ct)).Any())
        {
            return "Ingredients: the database isn't up to date. Run dotnet ef database update --context IngredientsDbContext first.";
        }

        if (await db.Ingredients.AnyAsync(ct))
        {
            return "Ingredients: the Ingredient List already has entries, nothing added.";
        }

        var families = await db.Set<ChemicalFamilyRef>().AsNoTracking().ToDictionaryAsync(f => f.Name, f => f.Id, ct);
        var functions = await db.Set<RegulatoryFunctionRef>().AsNoTracking().ToDictionaryAsync(f => f.Name, f => f.Id, ct);
        if (families.Count == 0 || functions.Count == 0)
        {
            return "Ingredients: add the MasterData lists first, nothing added.";
        }

        var samples = FakeIngredientService.SeedData.Ingredients(() => []).ToList();
        foreach (var sample in samples)
        {
            var ingredient = new Ingredient(
                sample.InciName,
                Find(families, sample.ChemicalFamily),
                Find(functions, sample.RegulatoryFunction),
                ToFacts(sample),
                sample.CasNumbers);
            if (!sample.IsActive)
            {
                ingredient.Deactivate();
            }

            db.Ingredients.Add(ingredient);

            // One save per ingredient keeps the codes in the same order as the prototype (INCI0001 = first name).
            await db.SaveChangesAsync(ct);
        }

        return $"Ingredients: added {samples.Count} ingredients.";
    }

    private static int? Find(Dictionary<string, int> list, string? name) =>
        name is not null && list.TryGetValue(name, out var id) ? id : null;

    private static IngredientFacts ToFacts(IngredientDetailsDto s) => new()
    {
        MolecularFormula = s.MolecularFormula,
        MolecularWeight = s.MolecularWeight,
        EuRegulation = s.EuRegulation,
        EuAnnex = s.EuAnnex,
        Restriction = s.Restriction,
        EuOpinion = s.EuOpinion,
        ChinaListed = s.ChinaListed,
        EndocrineDisruptor = s.EndocrineDisruptor,
        Cmr = s.Cmr,
        DermalAbsorption = s.DermalAbsorption,
        Noael = s.Noael,
        Biodegradability = s.Biodegradability,
        Pbt = s.Pbt,
        AquaticToxicity = s.AquaticToxicity,
        HazardStatements = s.HazardStatements,
        YukaRating = s.YukaRating,
        InciBeautyRating = s.InciBeautyRating,
        BeeslineRating = s.BeeslineRating,
        Comments = s.Comments,
    };
}
