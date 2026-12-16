using Beesline.BeeSample.Ingredients.Domain;
using Beesline.BeeSample.SharedKernel.Auditing;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging;

namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>
/// Stage A (FEATURE_STANDARD §7), kept for demos and Web tests: invented ingredients held in memory, so the screens can be clicked through
/// before the database exists. Filters, sorting, paging and the business rules the screens show (duplicate
/// names, incomplete flag, in-use check, concurrency) behave as the real service will. All data is invented.
/// Changes last until the app restarts.
/// </summary>
internal sealed class FakeIngredientService(
    FakeIngredientService.Store store,
    ICurrentUser currentUser,
    IClock clock,
    ILogger<FakeIngredientService> logger) : IIngredientService
{
    public Task<PagedResult<IngredientListItemDto>> ListAsync(IngredientListQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);

        IEnumerable<IngredientDetailsDto> rows = store.Snapshot();
        rows = query.Status switch
        {
            IngredientStatusFilter.Inactive => rows.Where(i => !i.IsActive),
            IngredientStatusFilter.All => rows,
            _ => rows.Where(i => i.IsActive),
        };
        if (query.IncompleteOnly == true)
        {
            rows = rows.Where(i => i.IsIncomplete);
        }

        if (query.SearchTerm is { } term)
        {
            rows = rows.Where(i => Matches(i, term));
        }

        var sorted = Sort(rows, query).ToList();
        var page = sorted.Skip(query.Skip).Take(query.SafePageSize).Select(ToListItem).ToList();
        return Task.FromResult(new PagedResult<IngredientListItemDto>(page, sorted.Count, query.SafePage, query.SafePageSize));
    }

    public Task<Result<IngredientDetailsDto>> GetAsync(int id, CancellationToken ct) =>
        Task.FromResult(store.Find(id) is { } ingredient
            ? Result<IngredientDetailsDto>.Success(ingredient)
            : Result<IngredientDetailsDto>.Failure(NotFound()));

    public Task<IngredientLookupsDto> GetLookupsAsync(int? chemicalFamilyId, int? regulatoryFunctionId, CancellationToken ct) =>
        Task.FromResult(new IngredientLookupsDto(SeedData.ChemicalFamilies, SeedData.RegulatoryFunctions));

    public Task<Result<int>> CreateAsync(CreateIngredientCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = store.Write(all =>
        {
            if (CheckFields(command, all, exceptId: null) is { } error)
            {
                return Result<int>.Failure(error);
            }

            var id = all.Count == 0 ? 1 : all.Max(i => i.Id) + 1;
            var audit = new AuditInfo(UserName, clock.UtcNow, null, null);
            all.Add(Build(command, id, $"INCI{id:0000}", isActive: true, usedIn: [], audit, store.NextVersion()));
            return Result<int>.Success(id);
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Ingredient {IngredientId} created by {UserId}", result.Value, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<Result> UpdateAsync(UpdateIngredientCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = store.Write(all =>
        {
            var index = all.FindIndex(i => i.Id == command.Id);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            var current = all[index];
            if (!current.RowVersion.AsSpan().SequenceEqual(command.RowVersion))
            {
                return Result.Failure(Error.Conflict(
                    "Ingredients.Changed",
                    "Someone else saved this ingredient after you opened it. Reload the page to see their changes, then make yours again."));
            }

            if (CheckFields(command, all, exceptId: command.Id) is { } error)
            {
                return Result.Failure(error);
            }

            var audit = current.Audit with { ModifiedBy = UserName, ModifiedAtUtc = clock.UtcNow };
            all[index] = Build(command, current.Id, current.Code, current.IsActive, current.UsedIn, audit, store.NextVersion());
            return Result.Success();
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Ingredient {IngredientId} updated by {UserId}", command.Id, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<Result> DeactivateAsync(int id, CancellationToken ct)
    {
        var result = store.Write(all =>
        {
            var index = all.FindIndex(i => i.Id == id);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            var current = all[index];
            if (current.UsedIn.Count > 0)
            {
                var codes = string.Join(", ", current.UsedIn.Select(u => u.SampleCode));
                return Result.Failure(Error.Conflict(
                    "Ingredients.InUse",
                    $"{current.Code} is still used by {codes}. Replace it on those samples, then deactivate it."));
            }

            all[index] = SetActive(current, isActive: false);
            return Result.Success();
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Ingredient {IngredientId} deactivated by {UserId}", id, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<Result> ReactivateAsync(int id, CancellationToken ct)
    {
        var result = store.Write(all =>
        {
            var index = all.FindIndex(i => i.Id == id);
            if (index < 0)
            {
                return Result.Failure(NotFound());
            }

            all[index] = SetActive(all[index], isActive: true);
            return Result.Success();
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Ingredient {IngredientId} reactivated by {UserId}", id, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    /// <summary>Ingredient rule 5: incomplete when all 16 regulatory, safety, environmental and rating fields are empty.</summary>
    internal static bool IsIncomplete(IngredientDetailsDto i) =>
        i.EuRegulation is null && IsBlank(i.EuAnnex) && IsBlank(i.Restriction) && IsBlank(i.EuOpinion)
        && i.ChinaListed is null && i.EndocrineDisruptor is null && i.Cmr is null && IsBlank(i.DermalAbsorption)
        && i.Noael is null && i.Biodegradability is null && i.Pbt is null && i.AquaticToxicity is null
        && IsBlank(i.HazardStatements) && i.YukaRating is null && i.InciBeautyRating is null && i.BeeslineRating is null;

    /// <summary>Ingredient rule 2: names are unique ignoring case and spacing.</summary>
    internal static string NameKey(string name) => Ingredient.KeyFor(name);

    private string UserName => currentUser.DisplayName ?? "Unknown user";

    private static Error NotFound() => Error.NotFound(
        "Ingredients.NotFound",
        "This ingredient doesn't exist. Go back to the Ingredient List and search for it.");

    private static Error? CheckFields(IngredientFields fields, List<IngredientDetailsDto> all, int? exceptId)
    {
        var key = NameKey(fields.InciName);
        var duplicate = all.Find(i => i.Id != exceptId && NameKey(i.InciName) == key);
        if (duplicate is not null)
        {
            return Error.Validation(
                "Ingredients.DuplicateName",
                $"{duplicate.InciName} already exists as {duplicate.Code}. Open that ingredient instead of adding it again.",
                nameof(IngredientFields.InciName));
        }

        if (fields.ChemicalFamilyId is { } familyId && SeedData.ChemicalFamilies.All(f => f.Id != familyId))
        {
            return Error.Validation(
                "Ingredients.UnknownChemicalFamily", "Choose a chemical family from the list.", nameof(IngredientFields.ChemicalFamilyId));
        }

        if (fields.RegulatoryFunctionId is { } functionId && SeedData.RegulatoryFunctions.All(f => f.Id != functionId))
        {
            return Error.Validation(
                "Ingredients.UnknownRegulatoryFunction", "Choose a regulatory function from the list.", nameof(IngredientFields.RegulatoryFunctionId));
        }

        return null;
    }

    private IngredientDetailsDto SetActive(IngredientDetailsDto current, bool isActive) => current with
    {
        IsActive = isActive,
        Audit = current.Audit with { ModifiedBy = UserName, ModifiedAtUtc = clock.UtcNow },
        RowVersion = store.NextVersion(),
    };

    private static IngredientDetailsDto Build(
        IngredientFields f,
        int id,
        string code,
        bool isActive,
        IReadOnlyList<IngredientUsageDto> usedIn,
        AuditInfo audit,
        byte[] rowVersion)
    {
        var ingredient = new IngredientDetailsDto
        {
            Id = id,
            Code = code,
            InciName = f.InciName.Trim(),
            IsActive = isActive,
            IsIncomplete = false,
            ChemicalFamilyId = f.ChemicalFamilyId,
            ChemicalFamily = SeedData.ChemicalFamilies.FirstOrDefault(x => x.Id == f.ChemicalFamilyId)?.Name,
            RegulatoryFunctionId = f.RegulatoryFunctionId,
            RegulatoryFunction = SeedData.RegulatoryFunctions.FirstOrDefault(x => x.Id == f.RegulatoryFunctionId)?.Name,
            MolecularFormula = Clean(f.MolecularFormula),
            MolecularWeight = f.MolecularWeight,
            CasNumbers = f.CasNumbers.Select(c => c.Trim()).Where(c => c.Length > 0).Distinct(StringComparer.Ordinal).ToList(),
            EuRegulation = f.EuRegulation,
            EuAnnex = Clean(f.EuAnnex),
            Restriction = Clean(f.Restriction),
            EuOpinion = Clean(f.EuOpinion),
            ChinaListed = f.ChinaListed,
            EndocrineDisruptor = f.EndocrineDisruptor,
            Cmr = f.Cmr,
            DermalAbsorption = Clean(f.DermalAbsorption),
            Noael = f.Noael,
            Biodegradability = f.Biodegradability,
            Pbt = f.Pbt,
            AquaticToxicity = f.AquaticToxicity,
            HazardStatements = Clean(f.HazardStatements),
            YukaRating = f.YukaRating,
            InciBeautyRating = f.InciBeautyRating,
            BeeslineRating = f.BeeslineRating,
            Comments = Clean(f.Comments),
            UsedIn = usedIn,
            Audit = audit,
            RowVersion = rowVersion,
        };
        return ingredient with { IsIncomplete = IsIncomplete(ingredient) };
    }

    private static bool Matches(IngredientDetailsDto i, string term) =>
        i.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
        || i.InciName.Contains(term, StringComparison.OrdinalIgnoreCase)
        || (i.ChemicalFamily?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
        || (i.RegulatoryFunction?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
        || i.CasNumbers.Any(c => c.Contains(term, StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<IngredientDetailsDto> Sort(IEnumerable<IngredientDetailsDto> rows, IngredientListQuery query)
    {
        var sort = query.Sort ?? IngredientListQuery.SortByCode;
        IOrderedEnumerable<IngredientDetailsDto> ordered;
        if (string.Equals(sort, IngredientListQuery.SortByUsedIn, StringComparison.OrdinalIgnoreCase))
        {
            ordered = query.Desc ? rows.OrderByDescending(i => i.UsedIn.Count) : rows.OrderBy(i => i.UsedIn.Count);
        }
        else
        {
            Func<IngredientDetailsDto, string> key = sort.ToUpperInvariant() switch
            {
                "NAME" => i => i.InciName,
                "FAMILY" => i => i.ChemicalFamily ?? string.Empty,
                "FUNCTION" => i => i.RegulatoryFunction ?? string.Empty,
                _ => i => i.Code,
            };
            ordered = query.Desc
                ? rows.OrderByDescending(key, StringComparer.OrdinalIgnoreCase)
                : rows.OrderBy(key, StringComparer.OrdinalIgnoreCase);
        }

        return ordered.ThenBy(i => i.Code, StringComparer.Ordinal);
    }

    private static IngredientListItemDto ToListItem(IngredientDetailsDto i) => new(
        i.Id, i.Code, i.InciName, i.ChemicalFamily, i.CasNumbers, i.RegulatoryFunction, i.UsedIn.Count, i.IsIncomplete, i.IsActive);

    private static bool IsBlank(string? value) => string.IsNullOrWhiteSpace(value);

    private static string? Clean(string? value) => IsBlank(value) ? null : value!.Trim();

    /// <summary>The in-memory ingredients, shared by every request (registered as a singleton).</summary>
    internal sealed class Store
    {
        private readonly Lock _lock = new();
        private readonly List<IngredientDetailsDto> _ingredients;
        private long _version;

        public Store()
        {
            _ingredients = SeedData.Ingredients(NextVersion).Select(i => i with { IsIncomplete = IsIncomplete(i) }).ToList();
        }

        public List<IngredientDetailsDto> Snapshot()
        {
            lock (_lock)
            {
                return [.. _ingredients];
            }
        }

        public IngredientDetailsDto? Find(int id)
        {
            lock (_lock)
            {
                return _ingredients.Find(i => i.Id == id);
            }
        }

        public T Write<T>(Func<List<IngredientDetailsDto>, T> change)
        {
            ArgumentNullException.ThrowIfNull(change);
            lock (_lock)
            {
                return change(_ingredients);
            }
        }

        public byte[] NextVersion() => BitConverter.GetBytes(Interlocked.Increment(ref _version));
    }

    /// <summary>Invented sample data. No real ingredient, CAS number or dossier value.</summary>
    internal static class SeedData
    {
        public static readonly IReadOnlyList<LookupItemDto> ChemicalFamilies = Lookups(
            "Aromatic esters", "Botanical extracts", "Esters", "Fatty alcohols", "Glycerides",
            "Glycols", "Minerals", "Polyglycerol esters", "Silicones", "Surfactants");

        public static readonly IReadOnlyList<LookupItemDto> RegulatoryFunctions = Lookups(
            "Absorbent", "Cleansing", "Emollient", "Emulsifying", "Humectant",
            "Perfuming", "Preservative", "Skin conditioning", "UV filter", "Viscosity controlling");

        private static readonly string[] _names =
        [
            "Lunaria Seed Ester", "Caprylyl Glacierate", "Polyglyceryl-7 Moonate", "Sodium Fernsulfate",
            "Hexyl Driftwoodate", "Cetearyl Amberol", "Velutine Glycol", "Zinc Marisol Oxide", "Opaline Silica",
            "Tidal Kelp Ferment", "Isoamyl Corallate", "Cocoyl Hollowate", "Benzyl Thistlate", "Glyceryl Lumenstearate",
            "Quillberry Seed Oil", "Sorrel Leaf Extract", "Dimethyl Cloudsiloxane", "Myrtlewood Alcohol",
            "Pentyl Heatherate", "Cinder Clay", "Lilac Bud Glyceride", "Stellar Amino Ester", "Sodium Rivermate",
            "Ambersap Butter",
        ];

        private static readonly IngredientUsageDto[] _samples =
        [
            new("SL-0101", "Velvet Fig Accord"), new("SL-0102", "Pearl Silk Emulsifier"),
            new("SL-0103", "Glacier Mint Oil"), new("SL-0104", "Sunbleached Cotton Wax"),
            new("SL-0105", "Rainleaf Hydrosol"), new("SL-0106", "Citrine Peel Oil"),
            new("SL-0107", "Copper Clay Colorant"), new("SL-0108", "Moss Ember Resin"),
        ];

        // Ingredients with no dossier data yet, and ingredients already deactivated.
        private static readonly int[] _incomplete = [8, 11, 17, 22];
        private static readonly int[] _inactive = [19, 23];

        public static IEnumerable<IngredientDetailsDto> Ingredients(Func<byte[]> nextVersion)
        {
            for (var i = 0; i < _names.Length; i++)
            {
                var bare = _incomplete.Contains(i);
                var inactive = _inactive.Contains(i);
                var created = new DateTime(2026, 1, 5, 9, 0, 0, DateTimeKind.Utc).AddDays(i * 3);
                var ingredient = new IngredientDetailsDto
                {
                    Id = i + 1,
                    Code = $"INCI{i + 1:0000}",
                    InciName = _names[i],
                    IsActive = !inactive,
                    IsIncomplete = false,
                    ChemicalFamilyId = ChemicalFamilies[i % ChemicalFamilies.Count].Id,
                    ChemicalFamily = ChemicalFamilies[i % ChemicalFamilies.Count].Name,
                    RegulatoryFunctionId = i % 8 == 7 ? null : RegulatoryFunctions[(i * 3) % RegulatoryFunctions.Count].Id,
                    RegulatoryFunction = i % 8 == 7 ? null : RegulatoryFunctions[(i * 3) % RegulatoryFunctions.Count].Name,
                    MolecularFormula = bare ? null : $"C{10 + i}H{20 + (2 * i)}O{2 + (i % 3)}",
                    MolecularWeight = bare ? null : Math.Round((12.011m * (10 + i)) + (1.008m * (20 + (2 * i))) + (15.999m * (2 + (i % 3))), 2),
                    CasNumbers = bare ? [] : i % 5 == 2
                        ? [$"99{i:00}-{10 + (i * 7 % 89):00}-{i % 10}", $"99{i:00}-{11 + (i * 7 % 89):00}-{(i + 3) % 10}"]
                        : [$"99{i:00}-{10 + (i * 7 % 89):00}-{i % 10}"],
                    UsedIn = bare || inactive ? [] : _samples.Skip(i % _samples.Length).Take(i % 4).ToList(),
                    Comments = i % 6 == 1 ? "Invented comment: dossier received from the supplier, review the restriction." : null,
                    Audit = new AuditInfo(
                        "Nadia Ferro", created, i % 3 == 0 ? "Omar Selim" : null, i % 3 == 0 ? created.AddDays(20) : null),
                    RowVersion = nextVersion(),
                };

                yield return bare ? ingredient : WithDossier(ingredient, i);
            }
        }

        private static IngredientDetailsDto WithDossier(IngredientDetailsDto ingredient, int i) => ingredient with
        {
            EuRegulation = i % 3 == 2 ? YesNoAnswer.No : YesNoAnswer.Yes,
            EuAnnex = i % 4 == 0 ? "III" : null,
            Restriction = i % 4 == 0 ? "Invented limit: max 2% in leave-on products" : null,
            EuOpinion = i % 5 == 0 ? "Invented opinion: safe as used" : null,
            ChinaListed = i % 6 == 5 ? YesNoAnswer.No : YesNoAnswer.Yes,
            EndocrineDisruptor = i % 9 == 3 ? DossierAnswer.NotAvailable : DossierAnswer.No,
            Cmr = i % 10 == 3 ? DossierAnswer.Yes : DossierAnswer.No,
            DermalAbsorption = i % 3 == 1 ? $"{((i % 5) + 1) * 5}%" : null,
            Noael = i % 4 == 1 ? 100 + (i * 10) : null,
            Biodegradability = (Biodegradability)((i % 3) + 1),
            Pbt = YesNoAnswer.No,
            AquaticToxicity = i % 5 == 3 ? YesNoAnswer.Yes : YesNoAnswer.No,
            HazardStatements = i % 5 == 3 ? "H411" : null,
            YukaRating = 1 + ((i * 2) % 5),
            InciBeautyRating = 1 + ((i * 3) % 5),
            BeeslineRating = i % 7 == 6 ? null : 1 + ((i + 2) % 5),
        };

        private static List<LookupItemDto> Lookups(params string[] names) =>
            names.Select((name, index) => new LookupItemDto(index + 1, name)).ToList();
    }
}
