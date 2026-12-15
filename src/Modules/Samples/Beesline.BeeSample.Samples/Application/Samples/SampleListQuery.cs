using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.SharedKernel.Paging;

namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// Sample Library filters, on top of paging, sorting and search. Search matches the code, RM name, supplier,
/// function, physical form, category, orientation, source, project, batch, serial number and the INCI names of
/// linked ingredients. The default sort is newest first.
/// </summary>
public sealed class SampleListQuery : ListQuery
{
    public const string SortByCode = "code";
    public const string SortByName = "name";
    public const string SortByCategory = "category";
    public const string SortBySupplier = "supplier";
    public const string SortByRemaining = "remaining";
    public const string SortByReceived = "received";
    public const string SortByExpires = "expires";
    public const string SortByCreated = "created";

    /// <summary>Null shows active samples only.</summary>
    [Display(Name = "Show")]
    public SampleStatusFilter? Status { get; init; }

    /// <summary>Only samples with nothing left in stock.</summary>
    [Display(Name = "Stock")]
    public bool? ZeroStockOnly { get; init; }
}

/// <summary>Which samples the library shows instead of the active ones.</summary>
public enum SampleStatusFilter
{
    [Display(Name = "Discarded")]
    Discarded = 1,
}
