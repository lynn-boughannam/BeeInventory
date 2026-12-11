using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>Query string keys shared by list screens (sort, page and search live in the URL).</summary>
public static class ListQueryKeys
{
    public const string Page = "page";
    public const string PageSize = "pageSize";
    public const string Sort = "sort";
    public const string Desc = "desc";
    public const string Search = "search";
    public const string Tab = "tab";
}

public static class QueryStrings
{
    /// <summary>The current URL with some query values replaced; a null value removes the key.</summary>
    public static string WithQuery(this HttpRequest request, IReadOnlyDictionary<string, string?> changes)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Build($"{request.PathBase}{request.Path}", request.Query, changes);
    }

    public static string Build(
        string path,
        IEnumerable<KeyValuePair<string, StringValues>> query,
        IReadOnlyDictionary<string, string?> changes)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(changes);

        var values = new List<KeyValuePair<string, string?>>();
        foreach (var (key, existing) in query)
        {
            if (changes.Keys.Any(k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            foreach (var value in existing)
            {
                values.Add(new(key, value));
            }
        }

        foreach (var (key, value) in changes)
        {
            if (value is not null)
            {
                values.Add(new(key, value));
            }
        }

        return QueryHelpers.AddQueryString(path, values);
    }
}
