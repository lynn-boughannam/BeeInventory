namespace Beesline.BeeSample.Web.Infrastructure;

public static class Pager
{
    /// <summary>
    /// Page numbers to show: always the first and last, plus <paramref name="radius"/> pages either side of the
    /// current one. A null entry is a gap ("…").
    /// </summary>
    public static IReadOnlyList<int?> Window(int current, int pageCount, int radius = 2)
    {
        var pages = new List<int?>();
        if (pageCount <= 0)
        {
            return pages;
        }

        var start = Math.Max(2, current - radius);
        var end = Math.Min(pageCount - 1, current + radius);

        pages.Add(1);
        if (start > 2)
        {
            pages.Add(null);
        }

        for (var page = start; page <= end; page++)
        {
            pages.Add(page);
        }

        if (end < pageCount - 1)
        {
            pages.Add(null);
        }

        if (pageCount > 1)
        {
            pages.Add(pageCount);
        }

        return pages;
    }
}
