namespace Beesline.BeeSample.Samples.Application.Reports;

/// <summary>
/// The Library status report: the active library (discarded samples left out), how much of it has stock, how
/// much formulators have used (at least one return logged), and where samples concentrate.
/// </summary>
public sealed record LibraryStatusDto
{
    public required int Active { get; init; }

    public required int Discarded { get; init; }

    /// <summary>Something left across the pieces in stock or checked out.</summary>
    public required int Available { get; init; }

    /// <summary>Nothing left, including samples never received (stock rule 3: zero or available).</summary>
    public required int ZeroStock { get; init; }

    public required int Used { get; init; }

    public required IReadOnlyList<ReportShareDto> ByCategory { get; init; }

    public required IReadOnlyList<ReportShareDto> TopSuppliers { get; init; }

    public required IReadOnlyList<ReportShareDto> TopLocationCategories { get; init; }

    public required IReadOnlyList<ReportFindingDto> Findings { get; init; }
}
