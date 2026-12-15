using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Paging;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>The Sample Library: filters, sort and page from the URL, and one page of rows.</summary>
public sealed class SampleIndexViewModel
{
    public required SampleListQuery Query { get; init; }

    public required PagedResult<SampleRowViewModel> Items { get; init; }

    /// <summary>Options of the "Stock" filter; the empty option shows every sample.</summary>
    public static IReadOnlyList<SelectListItem> StockOptions => [new("Zero stock only", "true")];

    public static SampleIndexViewModel From(SampleListQuery query, PagedResult<SampleListItemDto> result) =>
        new() { Query = query, Items = result.ToRows() };
}
