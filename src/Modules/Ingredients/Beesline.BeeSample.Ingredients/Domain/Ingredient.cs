using Beesline.BeeSample.SharedKernel.Domain;

namespace Beesline.BeeSample.Ingredients.Domain;

/// <summary>
/// One INCI in the Ingredient List, the master record every sample and order links to. The INCI name is the only
/// required field (ingredient rule 1); everything else arrives in pieces from dossiers. Ingredients are
/// deactivated, never deleted (requirements, decision 4).
/// </summary>
public sealed class Ingredient : Entity
{
    public const int MaxNameLength = 200;

    private readonly List<IngredientCasNumber> _casNumbers = [];

    public Ingredient(string inciName, int? chemicalFamilyId, int? regulatoryFunctionId, IngredientFacts facts, IEnumerable<string> casNumbers)
    {
        Rename(inciName);
        Classify(chemicalFamilyId, regulatoryFunctionId);
        Record(facts);
        SetCasNumbers(casNumbers);
        IsActive = true;
    }

    private Ingredient()
    {
        // For EF Core.
    }

    /// <summary>
    /// INCI0001, INCI0002, … Assigned by the database from a sequence when the ingredient is first saved, so codes
    /// never repeat and can't be edited (ingredient rule 2). Empty until then.
    /// </summary>
    public string Code { get; private set; } = string.Empty;

    public string InciName { get; private set; } = string.Empty;

    /// <summary>The name without spaces, in upper case. Unique, so "Cetearyl Alcohol" and "cetearyl  ALCOHOL" clash (rule 2).</summary>
    public string NameKey { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    /// <summary>All 16 regulatory, safety, environmental and rating fields are empty (rule 5). A warning only (rule 6).</summary>
    public bool IsIncomplete { get; private set; }

    /// <summary>A MasterData chemical family.</summary>
    public int? ChemicalFamilyId { get; private set; }

    /// <summary>A MasterData regulatory function.</summary>
    public int? RegulatoryFunctionId { get; private set; }

    public IngredientFacts Facts { get; private set; } = new();

    /// <summary>In the order they were added. No duplicates (rule 3).</summary>
    public IReadOnlyList<IngredientCasNumber> CasNumbers => _casNumbers;

    /// <summary>Concurrency token (rowversion).</summary>
    public byte[] RowVersion { get; private set; } = [];

    public void Rename(string inciName)
    {
        var trimmed = inciName?.Trim() ?? string.Empty;
        if (trimmed.Length is 0 or > MaxNameLength)
        {
            throw new ArgumentException($"An INCI name is 1 to {MaxNameLength} characters.", nameof(inciName));
        }

        InciName = trimmed;
        NameKey = KeyFor(trimmed);
    }

    public void Classify(int? chemicalFamilyId, int? regulatoryFunctionId)
    {
        ChemicalFamilyId = chemicalFamilyId;
        RegulatoryFunctionId = regulatoryFunctionId;
    }

    /// <summary>Replaces the identity, dossier and rating facts, and works out the incomplete flag again.</summary>
    public void Record(IngredientFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        facts.EnsureValid();
        Facts = facts.Normalized();
        IsIncomplete = Facts.IsIncomplete;
    }

    /// <summary>
    /// Keeps the numbers given, trimmed and without duplicates (rule 3). Existing numbers keep their place.
    /// Returns true when the list changed.
    /// </summary>
    public bool SetCasNumbers(IEnumerable<string> casNumbers)
    {
        ArgumentNullException.ThrowIfNull(casNumbers);

        var wanted = casNumbers
            .Select(n => n?.Trim() ?? string.Empty)
            .Where(n => n.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var removed = _casNumbers.RemoveAll(c => !wanted.Contains(c.Number, StringComparer.Ordinal));
        var added = wanted.Where(n => _casNumbers.TrueForAll(c => c.Number != n)).Select(n => new IngredientCasNumber(n)).ToList();
        _casNumbers.AddRange(added);
        return removed > 0 || added.Count > 0;
    }

    /// <summary>A deactivated ingredient stays on existing records but can't be picked for new ones.</summary>
    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;

    /// <summary>The comparison key for a name: no whitespace, upper case.</summary>
    public static string KeyFor(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return string.Concat(name.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
    }
}

/// <summary>
/// The optional facts of an ingredient: identity details, the 16 regulatory, safety, environmental and rating
/// fields, and comments. Null means "not recorded".
/// </summary>
public sealed record IngredientFacts
{
    public const int MaxFormulaLength = 100;
    public const int MaxAnnexLength = 100;
    public const int MaxRestrictionLength = 500;
    public const int MaxOpinionLength = 500;
    public const int MaxDermalAbsorptionLength = 100;
    public const int MaxHazardStatementsLength = 200;
    public const int MaxCommentsLength = 2000;
    public const decimal MaxMeasure = 1_000_000m;

    public string? MolecularFormula { get; init; }

    /// <summary>g/mol, above 0.</summary>
    public decimal? MolecularWeight { get; init; }

    public YesNoAnswer? EuRegulation { get; init; }

    public string? EuAnnex { get; init; }

    public string? Restriction { get; init; }

    public string? EuOpinion { get; init; }

    public YesNoAnswer? ChinaListed { get; init; }

    public DossierAnswer? EndocrineDisruptor { get; init; }

    public DossierAnswer? Cmr { get; init; }

    public string? DermalAbsorption { get; init; }

    /// <summary>mg/kg bw/day, 0 or more.</summary>
    public decimal? Noael { get; init; }

    public Biodegradability? Biodegradability { get; init; }

    public YesNoAnswer? Pbt { get; init; }

    public YesNoAnswer? AquaticToxicity { get; init; }

    public string? HazardStatements { get; init; }

    /// <summary>1–5; 5 is best.</summary>
    public int? YukaRating { get; init; }

    public int? InciBeautyRating { get; init; }

    public int? BeeslineRating { get; init; }

    public string? Comments { get; init; }

    /// <summary>Rule 5: all 16 regulatory, safety, environmental and rating fields are empty. "No" and "Not available" count as filled.</summary>
    public bool IsIncomplete =>
        EuRegulation is null && IsBlank(EuAnnex) && IsBlank(Restriction) && IsBlank(EuOpinion)
        && ChinaListed is null && EndocrineDisruptor is null && Cmr is null && IsBlank(DermalAbsorption)
        && Noael is null && Biodegradability is null && Pbt is null && AquaticToxicity is null
        && IsBlank(HazardStatements) && YukaRating is null && InciBeautyRating is null && BeeslineRating is null;

    /// <summary>Text trimmed; blank text becomes null.</summary>
    public IngredientFacts Normalized() => this with
    {
        MolecularFormula = Clean(MolecularFormula),
        EuAnnex = Clean(EuAnnex),
        Restriction = Clean(Restriction),
        EuOpinion = Clean(EuOpinion),
        DermalAbsorption = Clean(DermalAbsorption),
        HazardStatements = Clean(HazardStatements),
        Comments = Clean(Comments),
    };

    /// <summary>Guards the rules a screen should already have checked. Breaking one is a bug, so it throws.</summary>
    internal void EnsureValid()
    {
        CheckLength(MolecularFormula, MaxFormulaLength, nameof(MolecularFormula));
        CheckLength(EuAnnex, MaxAnnexLength, nameof(EuAnnex));
        CheckLength(Restriction, MaxRestrictionLength, nameof(Restriction));
        CheckLength(EuOpinion, MaxOpinionLength, nameof(EuOpinion));
        CheckLength(DermalAbsorption, MaxDermalAbsorptionLength, nameof(DermalAbsorption));
        CheckLength(HazardStatements, MaxHazardStatementsLength, nameof(HazardStatements));
        CheckLength(Comments, MaxCommentsLength, nameof(Comments));

        if (MolecularWeight is <= 0 or > MaxMeasure)
        {
            throw new ArgumentOutOfRangeException(nameof(MolecularWeight), MolecularWeight, "A molecular weight is above 0.");
        }

        if (Noael is < 0 or > MaxMeasure)
        {
            throw new ArgumentOutOfRangeException(nameof(Noael), Noael, "A NOAEL is 0 or more.");
        }

        CheckRating(YukaRating, nameof(YukaRating));
        CheckRating(InciBeautyRating, nameof(InciBeautyRating));
        CheckRating(BeeslineRating, nameof(BeeslineRating));
        CheckDefined(EuRegulation, nameof(EuRegulation));
        CheckDefined(ChinaListed, nameof(ChinaListed));
        CheckDefined(EndocrineDisruptor, nameof(EndocrineDisruptor));
        CheckDefined(Cmr, nameof(Cmr));
        CheckDefined(Biodegradability, nameof(Biodegradability));
        CheckDefined(Pbt, nameof(Pbt));
        CheckDefined(AquaticToxicity, nameof(AquaticToxicity));
    }

    private static void CheckLength(string? value, int max, string name)
    {
        if (value?.Trim().Length > max)
        {
            throw new ArgumentException($"{name} is {max} characters at most.", name);
        }
    }

    private static void CheckRating(int? rating, string name)
    {
        if (rating is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(name, rating, "A rating is 1 to 5.");
        }
    }

    private static void CheckDefined<TEnum>(TEnum? value, string name)
        where TEnum : struct, Enum
    {
        if (value is { } v && !Enum.IsDefined(v))
        {
            throw new ArgumentOutOfRangeException(name, value, "Not one of the allowed answers.");
        }
    }

    private static bool IsBlank(string? value) => string.IsNullOrWhiteSpace(value);

    private static string? Clean(string? value) => IsBlank(value) ? null : value!.Trim();
}
