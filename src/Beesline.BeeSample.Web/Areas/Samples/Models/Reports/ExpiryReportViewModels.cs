using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Reports;

/// <summary>The Expiry report's filters, bound from the query string so a report can be shared as a link.</summary>
public sealed class ExpiryReportFilter
{
    [DataType(DataType.Date)]
    [Display(Name = "Received from", Description = "Leave both dates empty to report on the whole library.")]
    public DateOnly? ReceivedFrom { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Received to")]
    public DateOnly? ReceivedTo { get; set; }

    [Range(2000, 2100, ErrorMessage = "Enter a year from 2000 to 2100.")]
    [Display(Name = "Split year", Description = "Samples received before it are the older intake; from it on, the recent one.")]
    public int? SplitYear { get; set; }
}

/// <summary>The Expiry report page: the filters, and the report when they are valid.</summary>
public sealed class ExpiryReportViewModel
{
    public required ExpiryReportFilter Filter { get; init; }

    public ExpiryReportPage? Report { get; init; }
}

/// <summary>The report, formatted for display.</summary>
public sealed class ExpiryReportPage
{
    public required string InScope { get; init; }

    public required string Expired { get; init; }

    public required string ExpiredCaption { get; init; }

    public required string ExpiringSoon { get; init; }

    public required string ExpiringSoonCaption { get; init; }

    /// <summary>"0 / 15".</summary>
    public required string Intake { get; init; }

    /// <summary>"Received before 2026 / from 2026".</summary>
    public required string IntakeCaption { get; init; }

    public required string OlderTitle { get; init; }

    public required string RecentTitle { get; init; }

    public required IReadOnlyList<BarItem> ByLocation { get; init; }

    public required IReadOnlyList<BarItem> ByCategory { get; init; }

    public required IReadOnlyList<BarItem> ByHazard { get; init; }

    public required IReadOnlyList<BarItem> OlderMix { get; init; }

    public required IReadOnlyList<BarItem> RecentMix { get; init; }

    public required IReadOnlyList<(string Title, string Text)> Findings { get; init; }
}
