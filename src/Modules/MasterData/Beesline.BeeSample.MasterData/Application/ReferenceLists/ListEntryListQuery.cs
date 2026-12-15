using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.SharedKernel.Paging;

namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>Which list to show, and its filters, on top of paging, sorting and search (search matches the name).</summary>
public sealed class ListEntryListQuery : ListQuery
{
    public const string SortByName = "name";

    /// <summary>Null shows the default list.</summary>
    [Display(Name = "List")]
    public ReferenceList? List { get; init; }

    /// <summary>Null shows active entries only.</summary>
    [Display(Name = "Show")]
    public ListEntryStatusFilter? Status { get; init; }

    /// <summary>The list to show: the one asked for if it exists, otherwise the default.</summary>
    public ReferenceList SafeList => List is { } list && Enum.IsDefined(list) ? list : ReferenceListNames.Default;
}

/// <summary>Which entries the list shows besides the active ones.</summary>
public enum ListEntryStatusFilter
{
    [Display(Name = "Inactive")]
    Inactive = 1,

    [Display(Name = "Active and inactive")]
    All = 2,
}
