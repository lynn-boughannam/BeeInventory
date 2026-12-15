using Beesline.BeeSample.MasterData.Application.ReferenceLists;
using Beesline.BeeSample.SharedKernel.Paging;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.MasterData.Models.ReferenceLists;

/// <summary>One reference list: which list, filters, sort and page from the URL, and one page of rows.</summary>
public sealed class ListEntryIndexViewModel
{
    public required ListEntryListQuery Query { get; init; }

    public required PagedResult<ListEntryRowViewModel> Items { get; init; }

    public ReferenceList List => Query.SafeList;

    /// <summary>Options of the "List" filter. The empty option is the default list, so it isn't repeated.</summary>
    public static IReadOnlyList<SelectListItem> ListOptions =>
    [
        .. Enum.GetValues<ReferenceList>()
            .Where(l => l != ReferenceListNames.Default)
            .Select(l => new SelectListItem(l.Title(), l.ToString())),
    ];

    public static ListEntryIndexViewModel From(ListEntryListQuery query, PagedResult<ListEntryListItemDto> result) =>
        new() { Query = query, Items = result.ToRows() };
}
