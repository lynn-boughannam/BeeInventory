using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Application.Reports;

/// <summary>
/// The Category deep-dive's filters. With no dates, every receipt counts; the library share is never filtered.
/// </summary>
public sealed record CategoryReportQuery(SampleCategory Category, DateOnly? ReceivedFrom, DateOnly? ReceivedTo);

/// <summary>
/// One category: its share of the library and of receipts, how much of it formulators use, and the same per
/// subcategory. Subcategories are the orientation for Fragrance; other categories have none yet (D16), so their
/// samples are one "Unspecified" group.
/// </summary>
public sealed record CategoryReportDto
{
    public required string Category { get; init; }

    /// <summary>Active samples of the category received in the date range (all of them without a range).</summary>
    public required int InScope { get; init; }

    public required int LibraryCount { get; init; }

    public required int LibraryTotal { get; init; }

    public required int ReceiptsCount { get; init; }

    public required int ReceiptsTotal { get; init; }

    public required int Used { get; init; }

    /// <summary>Largest first.</summary>
    public required IReadOnlyList<SubcategoryUseDto> Subcategories { get; init; }

    public required IReadOnlyList<ReportFindingDto> Findings { get; init; }
}

/// <summary>A subcategory: samples held, how many formulators used, and the share used (0–1).</summary>
public sealed record SubcategoryUseDto(string Label, int Count, int Used)
{
    public double UsedShare => Count == 0 ? 0 : (double)Used / Count;
}
