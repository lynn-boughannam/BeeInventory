using System.Globalization;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Time;

namespace Beesline.BeeSample.Samples.Application.Reports;

/// <summary>Stage A (FEATURE_STANDARD §7): the reports computed from the in-memory samples.</summary>
internal sealed class FakeReportService(FakeSampleService.Store store, IClock clock) : IReportService
{
    /// <summary>Charts keep this many entries and group the rest as "Other", so nothing is dropped.</summary>
    public const int TopEntries = 5;

    private const string Other = "Other";

    private const string Unspecified = "Unspecified";

    private const int MinStockingSamples = 5;

    private const int MinStockingSubcategories = 3;

    public Task<Result<ExpiryReportDto>> GetExpiryAsync(ExpiryReportQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (DateRangeError(query.ReceivedFrom, query.ReceivedTo) is { } error)
        {
            return Task.FromResult(Result<ExpiryReportDto>.Failure(error));
        }

        var today = DateOnly.FromDateTime(clock.UtcNow);
        var soonBefore = today.AddDays(ExpiryReportDto.SoonDays);
        var scope = store.Snapshot()
            .Where(s => s.Status == SampleStatus.Active && s.FirstReceivedOn is not null)
            .Where(s => query.ReceivedFrom is null || s.FirstReceivedOn >= query.ReceivedFrom)
            .Where(s => query.ReceivedTo is null || s.FirstReceivedOn <= query.ReceivedTo)
            .ToList();
        var expired = scope.Where(s => s.ExpiredPieces(today) > 0).ToList();
        var soon = scope.Where(s => s.ExpiredPieces(today) == 0 && s.ExpiresOn is { } e && e < soonBefore).ToList();
        var older = scope.Where(s => s.FirstReceivedOn!.Value.Year < query.SplitYear).ToList();
        var recent = scope.Where(s => s.FirstReceivedOn!.Value.Year >= query.SplitYear).ToList();

        var byLocation = Shares(expired, LocationCategory);
        var byCategory = Shares(expired, s => CategoryName(s.Category));
        var mix = CategoryMix(older, recent);

        var report = new ExpiryReportDto
        {
            Today = today,
            InScope = scope.Count,
            Expired = expired.Count,
            ExpiringSoon = soon.Count,
            SplitYear = query.SplitYear,
            Older = older.Count,
            Recent = recent.Count,
            ExpiredByLocation = byLocation,
            ExpiredByCategory = byCategory,
            ExpiredByHazard = Shares(expired, s => s.HazardClass == HazardClass.NonHazardous ? "Non-hazardous" : "Hazardous"),
            CategoryMix = mix,
            Findings = Findings(expired, soon, byLocation, mix, older.Count, recent.Count, query.SplitYear),
        };
        return Task.FromResult(Result<ExpiryReportDto>.Success(report));
    }

    public Task<LibraryStatusDto> GetLibraryStatusAsync(CancellationToken ct)
    {
        var all = store.Snapshot();
        var active = all.Where(s => s.Status == SampleStatus.Active).ToList();
        var byCategory = Shares(active, s => CategoryName(s.Category), top: 8);
        var suppliers = Shares(active, s => s.Supplier.Name, top: 6);
        var locations = Shares(active, LocationCategory, top: 8);
        var functions = Shares(active, s => s.Function.Name, top: 1);
        var findings = new List<ReportFindingDto>();
        if (active.Count == 0)
        {
            findings.Add(new("Library", "There are no active samples yet."));
        }
        else
        {
            findings.Add(Top("Top category", byCategory[0], active.Count));
            findings.Add(Top("Top supplier", suppliers[0], active.Count));
            findings.Add(Top("Top location category", locations[0], active.Count));
            findings.Add(Top("Top function", functions[0], active.Count));
        }

        return Task.FromResult(new LibraryStatusDto
        {
            Active = active.Count,
            Discarded = all.Count - active.Count,
            Available = active.Count(s => s.RemainingGrams > 0),
            ZeroStock = active.Count(s => s.RemainingGrams == 0),
            Used = active.Count(IsUsed),
            ByCategory = byCategory,
            TopSuppliers = suppliers,
            TopLocationCategories = locations,
            Findings = findings,
        });
    }

    public Task<Result<CategoryReportDto>> GetCategoryAsync(CategoryReportQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (DateRangeError(query.ReceivedFrom, query.ReceivedTo) is { } error)
        {
            return Task.FromResult(Result<CategoryReportDto>.Failure(error));
        }

        var active = store.Snapshot().Where(s => s.Status == SampleStatus.Active).ToList();
        var noRange = query.ReceivedFrom is null && query.ReceivedTo is null;
        bool InRange(SampleDetailsDto s) => s.FirstReceivedOn is { } received
            && (query.ReceivedFrom is null || received >= query.ReceivedFrom)
            && (query.ReceivedTo is null || received <= query.ReceivedTo);
        var name = CategoryName(query.Category);
        var scope = active.Where(s => s.Category == query.Category && (noRange || InRange(s))).ToList();
        var receipts = active.Where(InRange).ToList();
        var subcategories = scope
            .GroupBy(s => query.Category == SampleCategory.Fragrance && s.Orientation is { } o ? o.ToString() : Unspecified)
            .Select(g => new SubcategoryUseDto(g.Key, g.Count(), g.Count(IsUsed)))
            .OrderByDescending(g => g.Count)
            .ThenBy(g => g.Label, StringComparer.Ordinal)
            .ToList();

        return Task.FromResult(Result<CategoryReportDto>.Success(new CategoryReportDto
        {
            Category = name,
            InScope = scope.Count,
            LibraryCount = active.Count(s => s.Category == query.Category),
            LibraryTotal = active.Count,
            ReceiptsCount = receipts.Count(s => s.Category == query.Category),
            ReceiptsTotal = receipts.Count,
            Used = scope.Count(IsUsed),
            Subcategories = subcategories,
            Findings = CategoryFindings(name, subcategories),
        }));
    }

    /// <summary>
    /// Over- and under-stocked subcategories (rule C-15): only those with at least 5 samples, and only when there
    /// are at least 3 of them; otherwise null. Gap = rank by % used − rank by sample count (1 = highest). The 3
    /// largest positive gaps hold more than they are used (over-stocked); the 3 largest negative gaps, less (under-stocked).
    /// </summary>
    internal static (IReadOnlyList<string> Over, IReadOnlyList<string> Under)? Stocking(IReadOnlyList<SubcategoryUseDto> subcategories)
    {
        var compared = subcategories.Where(s => s.Count >= MinStockingSamples).ToList();
        if (compared.Count < MinStockingSubcategories)
        {
            return null;
        }

        var useRank = Ranks(compared.OrderByDescending(s => s.UsedShare).ThenBy(s => s.Label, StringComparer.Ordinal));
        var countRank = Ranks(compared.OrderByDescending(s => s.Count).ThenBy(s => s.Label, StringComparer.Ordinal));
        var gaps = compared.Select(s => (s.Label, Gap: useRank[s.Label] - countRank[s.Label])).ToList();
        return (
            [.. gaps.Where(g => g.Gap > 0).OrderByDescending(g => g.Gap).ThenBy(g => g.Label, StringComparer.Ordinal).Take(3).Select(g => g.Label)],
            [.. gaps.Where(g => g.Gap < 0).OrderBy(g => g.Gap).ThenBy(g => g.Label, StringComparer.Ordinal).Take(3).Select(g => g.Label)]);
    }

    private static Dictionary<string, int> Ranks(IEnumerable<SubcategoryUseDto> ordered) =>
        ordered.Select((s, i) => (s.Label, Rank: i + 1)).ToDictionary(x => x.Label, x => x.Rank, StringComparer.Ordinal);

    private static List<ReportFindingDto> CategoryFindings(string category, List<SubcategoryUseDto> subcategories)
    {
        if (subcategories.Count == 0)
        {
            return [new("Nothing in scope", $"No {category} samples are in scope.")];
        }

        var findings = new List<ReportFindingDto>();
        var best = subcategories.Where(s => s.Used > 0).OrderByDescending(s => s.UsedShare).ThenByDescending(s => s.Count).FirstOrDefault();
        findings.Add(new("Best used", best is null
            ? $"None of the {category} samples in scope has been used yet."
            : $"{best.Label} samples are the most used, at {Percent(best.UsedShare)}."));

        var untouched = subcategories.Where(s => s.Used == 0).ToList();
        if (untouched.Count > 0 && best is not null)
        {
            findings.Add(new("Never used", untouched.Count == 1
                ? $"None of the {Plural(untouched[0].Count, untouched[0].Label + " sample")} has been used."
                : $"{string.Join(", ", untouched.Select(s => s.Label))} have never been used."));
        }

        var largest = subcategories[0];
        findings.Add(new("Largest holding", $"{largest.Label} is the biggest subcategory with {Plural(largest.Count, "sample")}."));

        if (Stocking(subcategories) is { } stocking)
        {
            if (stocking.Over.Count > 0)
            {
                findings.Add(new("Over-stocked", $"{string.Join(", ", stocking.Over)}: held more than they are used."));
            }

            if (stocking.Under.Count > 0)
            {
                findings.Add(new("Under-stocked", $"{string.Join(", ", stocking.Under)}: used more than their share of samples."));
            }
        }
        else
        {
            findings.Add(new("Stocking", $"Over- and under-stocking is shown when at least {MinStockingSubcategories} subcategories have {MinStockingSamples} or more samples each."));
        }

        return findings;
    }

    private static ReportFindingDto Top(string title, ReportShareDto top, int total) =>
        new(title, $"{top.Label}, with {Count(top.Count)} of the {Plural(total, "active sample")}.");

    /// <summary>Used by formulators: at least one return logged.</summary>
    private static bool IsUsed(SampleDetailsDto s) => s.Transactions.Any(t => t.Kind == "Returned");

    private static Error? DateRangeError(DateOnly? from, DateOnly? to) =>
        from is { } start && to is { } end && end < start
            ? Error.Validation("Reports.DateRange", "The end of the reception date range can't be before its start.", nameof(ExpiryReportQuery.ReceivedTo))
            : null;

    /// <summary>Report definition: the source for Natural and Organic, "Fragrance · orientation" for fragrances, otherwise the category.</summary>
    internal static string LocationCategory(SampleDetailsDto s) =>
        s.Source is SampleSource.Natural or SampleSource.Organic ? s.Source.ToString()
        : s.Category == SampleCategory.Fragrance && s.Orientation is { } orientation ? $"Fragrance · {orientation}"
        : CategoryName(s.Category);

    internal static string CategoryName(SampleCategory category) =>
        category == SampleCategory.EssentialOils ? "Essential Oils" : category.ToString();

    /// <summary>Largest first (then by name), the top entries kept and the rest summed as "Other".</summary>
    internal static List<ReportShareDto> Shares(List<SampleDetailsDto> samples, Func<SampleDetailsDto, string> key, int top = TopEntries)
    {
        var groups = samples.GroupBy(key)
            .Select(g => (Label: g.Key, Count: g.Count()))
            .OrderByDescending(g => g.Count)
            .ThenBy(g => g.Label, StringComparer.Ordinal)
            .ToList();
        var shown = groups.Count > top ? groups.Take(top - 1).ToList() : groups;
        if (groups.Count > top)
        {
            shown.Add((Other, groups.Skip(top - 1).Sum(g => g.Count)));
        }

        return [.. shown.Select(g => new ReportShareDto(g.Label, g.Count, samples.Count == 0 ? 0 : (double)g.Count / samples.Count))];
    }

    private static List<CohortShareDto> CategoryMix(List<SampleDetailsDto> older, List<SampleDetailsDto> recent)
    {
        var all = older.Concat(recent).ToList();
        var labels = Shares(all, s => CategoryName(s.Category)).Select(s => s.Label).ToList();
        var named = labels.Where(l => l != Other).ToHashSet();
        string Label(SampleDetailsDto s) => named.Contains(CategoryName(s.Category)) ? CategoryName(s.Category) : Other;
        double Share(List<SampleDetailsDto> cohort, string label) =>
            cohort.Count == 0 ? 0 : (double)cohort.Count(s => Label(s) == label) / cohort.Count;
        return [.. labels.Select(l => new CohortShareDto(l, Share(older, l), Share(recent, l)))];
    }

    private static List<ReportFindingDto> Findings(
        List<SampleDetailsDto> expired,
        List<SampleDetailsDto> soon,
        List<ReportShareDto> byLocation,
        List<CohortShareDto> mix,
        int older,
        int recent,
        int splitYear)
    {
        var findings = new List<ReportFindingDto>();
        findings.Add(new("Most expired", expired.Count == 0
            ? "Nothing in scope has passed its expiry date."
            : $"{byLocation[0].Label} {(byLocation[0].Count == 1 ? "holds" : "hold")} {Count(byLocation[0].Count)} of the {Plural(expired.Count, "expired sample")}."));

        var soonText = soon.Count == 0
            ? $"Nothing else expires in the next {ExpiryReportDto.SoonDays} days."
            : $"{Plural(soon.Count, "sample")} {(soon.Count == 1 ? "expires" : "expire")} in the next {ExpiryReportDto.SoonDays} days, the first on {soon.Min(s => s.ExpiresOn)!.Value.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture)}.";
        findings.Add(new("Coming up", soonText));

        var year = splitYear.ToString(CultureInfo.InvariantCulture);
        if (older == 0 || recent == 0)
        {
            findings.Add(new("Shift in intake", $"Every sample in scope was received {(older == 0 ? "in or after" : "before")} {year}, so there is no older and recent intake to compare."));
        }
        else
        {
            var shift = mix.Where(m => m.Label != Other).OrderByDescending(m => Math.Abs(m.RecentShare - m.OlderShare)).First();
            findings.Add(new("Shift in intake", $"{shift.Label} went from {Percent(shift.OlderShare)} to {Percent(shift.RecentShare)} of receipts after the {year} split."));
        }

        return findings;
    }

    private static string Count(int n) => n.ToString(CultureInfo.InvariantCulture);

    private static string Plural(int n, string noun) => n == 1 ? $"1 {noun}" : $"{Count(n)} {noun}s";

    private static string Percent(double share) => share.ToString("0%", CultureInfo.InvariantCulture);
}
