namespace Beesline.BeeSample.SharedKernel.Paging;

/// <summary>Paging facts of a result, without its items. The grid reads this.</summary>
public interface IPagedResult
{
    int TotalCount { get; }

    int Page { get; }

    int PageSize { get; }

    /// <summary>Number of items on this page.</summary>
    int PageItemCount { get; }

    int PageCount { get; }

    /// <summary>1-based position of the first item on this page, or 0 when there are none.</summary>
    int FirstItem { get; }

    int LastItem { get; }

    bool HasPrevious { get; }

    bool HasNext { get; }
}

/// <summary>One page of a list, as returned by an application service.</summary>
public sealed class PagedResult<T> : IPagedResult
{
    public PagedResult(IReadOnlyList<T> items, int totalCount, int page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegative(totalCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        Items = items;
        TotalCount = totalCount;
        Page = page;
        PageSize = pageSize;
    }

    public IReadOnlyList<T> Items { get; }

    public int TotalCount { get; }

    public int Page { get; }

    public int PageSize { get; }

    public int PageItemCount => Items.Count;

    public int PageCount => (TotalCount + PageSize - 1) / PageSize;

    public int FirstItem => Items.Count == 0 ? 0 : ((Page - 1) * PageSize) + 1;

    public int LastItem => Items.Count == 0 ? 0 : ((Page - 1) * PageSize) + Items.Count;

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < PageCount;
}
