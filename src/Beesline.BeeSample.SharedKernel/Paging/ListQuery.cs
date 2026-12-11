namespace Beesline.BeeSample.SharedKernel.Paging;

/// <summary>
/// Paging, sorting and search for a list screen. Bound from the query string, so a list view can be shared by URL
/// (LOOK_AND_FEEL §4). Services read the Safe* values, never the raw ones.
/// </summary>
public sealed class ListQuery
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;
    private const int MaxPage = 100_000;

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>Sort key chosen by the screen (for example "code"); null means the screen's default.</summary>
    public string? Sort { get; init; }

    public bool Desc { get; init; }

    public string? Search { get; init; }

    public int SafePage => Math.Clamp(Page, 1, MaxPage);

    public int SafePageSize => PageSize is < 1 or > MaxPageSize ? DefaultPageSize : PageSize;

    public int Skip => (SafePage - 1) * SafePageSize;

    /// <summary>Trimmed search text, or null when there is none.</summary>
    public string? SearchTerm => string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();
}
