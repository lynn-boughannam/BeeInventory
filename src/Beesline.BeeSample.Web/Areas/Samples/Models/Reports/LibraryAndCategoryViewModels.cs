using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Reports;

/// <summary>Library status, formatted for display. No filters (reports table, business requirements).</summary>
public sealed class LibraryStatusViewModel
{
    public required string Active { get; init; }

    public required string ActiveCaption { get; init; }

    public required string Available { get; init; }

    public required string AvailableCaption { get; init; }

    public required string ZeroStock { get; init; }

    public required string ZeroStockCaption { get; init; }

    public required string Used { get; init; }

    public required string UsedCaption { get; init; }

    public required IReadOnlyList<BarItem> ByCategory { get; init; }

    public required IReadOnlyList<BarItem> TopSuppliers { get; init; }

    public required IReadOnlyList<BarItem> TopLocationCategories { get; init; }

    public required IReadOnlyList<(string Title, string Text)> Findings { get; init; }
}

/// <summary>The Category deep-dive's filters, bound from the query string.</summary>
public sealed class CategoryReportFilter
{
    [Display(Name = "Category")]
    public SampleCategory? Category { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Received from", Description = "Leave both dates empty to count every receipt.")]
    public DateOnly? ReceivedFrom { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Received to")]
    public DateOnly? ReceivedTo { get; set; }
}

/// <summary>The Category deep-dive page: the filters, and the report when they are valid.</summary>
public sealed class CategoryReportViewModel
{
    public required CategoryReportFilter Filter { get; init; }

    public CategoryReportPage? Report { get; init; }
}

/// <summary>The Category deep-dive, formatted for display.</summary>
public sealed class CategoryReportPage
{
    public required string Title { get; init; }

    public required string InScope { get; init; }

    public required string InScopeLabel { get; init; }

    public required string LibraryShare { get; init; }

    public required string LibraryShareCaption { get; init; }

    public required string ReceiptsShare { get; init; }

    public required string ReceiptsShareCaption { get; init; }

    public required string Used { get; init; }

    public required string UsedCaption { get; init; }

    /// <summary>Samples held per subcategory, largest first.</summary>
    public required IReadOnlyList<BarItem> Held { get; init; }

    /// <summary>% used per subcategory, in the same order as <see cref="Held"/>.</summary>
    public required IReadOnlyList<BarItem> UsedShare { get; init; }

    public required IReadOnlyList<(string Title, string Text)> Findings { get; init; }
}
