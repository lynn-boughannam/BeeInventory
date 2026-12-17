namespace Beesline.BeeSample.Samples.Application.Reports;

/// <summary>
/// The Expiry report's filters. With no dates, the whole library is reported on. Samples received before
/// <see cref="SplitYear"/> are the older intake; those received in or after it, the recent one.
/// </summary>
public sealed record ExpiryReportQuery(DateOnly? ReceivedFrom, DateOnly? ReceivedTo, int SplitYear);

/// <summary>
/// What has passed its expiry date, where it sits, and how an older intake compares with a recent one.
/// Discarded samples and samples never received are left out. A sample is expired when any piece still in stock
/// or checked out is past its date; expiring soon when its earliest such piece expires within 90 days.
/// </summary>
public sealed record ExpiryReportDto
{
    public const int SoonDays = 90;

    public required DateOnly Today { get; init; }

    public required int InScope { get; init; }

    public required int Expired { get; init; }

    public required int ExpiringSoon { get; init; }

    public DateOnly SoonBefore => Today.AddDays(SoonDays);

    public required int SplitYear { get; init; }

    public required int Older { get; init; }

    public required int Recent { get; init; }

    /// <summary>Where the expired stock sits: the source for Natural and Organic, the orientation for fragrances, otherwise the category.</summary>
    public required IReadOnlyList<ReportShareDto> ExpiredByLocation { get; init; }

    public required IReadOnlyList<ReportShareDto> ExpiredByCategory { get; init; }

    public required IReadOnlyList<ReportShareDto> ExpiredByHazard { get; init; }

    /// <summary>Each category's share of the older and of the recent intake.</summary>
    public required IReadOnlyList<CohortShareDto> CategoryMix { get; init; }

    public required IReadOnlyList<ReportFindingDto> Findings { get; init; }
}

/// <summary>A bar: how many, and their share of the whole (0–1). The top entries are kept and the rest grouped as "Other".</summary>
public sealed record ReportShareDto(string Label, int Count, double Share);

/// <summary>A category's share (0–1) of the samples received before and from the split year.</summary>
public sealed record CohortShareDto(string Label, double OlderShare, double RecentShare);

/// <summary>One line of the key findings, for example ("Most expired", "Chemicals hold 4 of the 14 expired samples.").</summary>
public sealed record ReportFindingDto(string Title, string Text);
