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

    public Task<Result<ExpiryReportDto>> GetExpiryAsync(ExpiryReportQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.ReceivedFrom is { } from && query.ReceivedTo is { } to && to < from)
        {
            return Task.FromResult(Result<ExpiryReportDto>.Failure(Error.Validation(
                "Reports.DateRange", "The end of the reception date range can't be before its start.", nameof(ExpiryReportQuery.ReceivedTo))));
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

    /// <summary>Report definition: the source for Natural and Organic, "Fragrance · orientation" for fragrances, otherwise the category.</summary>
    internal static string LocationCategory(SampleDetailsDto s) =>
        s.Source is SampleSource.Natural or SampleSource.Organic ? s.Source.ToString()
        : s.Category == SampleCategory.Fragrance && s.Orientation is { } orientation ? $"Fragrance · {orientation}"
        : CategoryName(s.Category);

    private static string CategoryName(SampleCategory category) =>
        category == SampleCategory.EssentialOils ? "Essential Oils" : category.ToString();

    /// <summary>Largest first (then by name), the top entries kept and the rest summed as "Other".</summary>
    private static List<ReportShareDto> Shares(List<SampleDetailsDto> samples, Func<SampleDetailsDto, string> key)
    {
        var groups = samples.GroupBy(key)
            .Select(g => (Label: g.Key, Count: g.Count()))
            .OrderByDescending(g => g.Count)
            .ThenBy(g => g.Label, StringComparer.Ordinal)
            .ToList();
        var shown = groups.Count > TopEntries ? groups.Take(TopEntries - 1).ToList() : groups;
        if (groups.Count > TopEntries)
        {
            shown.Add((Other, groups.Skip(TopEntries - 1).Sum(g => g.Count)));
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
