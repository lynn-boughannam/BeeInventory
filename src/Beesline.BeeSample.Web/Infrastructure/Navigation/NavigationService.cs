using System.Security.Claims;
using Beesline.BeeSample.SharedKernel.Navigation;
using Microsoft.AspNetCore.Authorization;

namespace Beesline.BeeSample.Web.Infrastructure.Navigation;

/// <summary>
/// Sidebar entries, breadcrumbs and record links, collected from every module's <see cref="INavigationContributor"/>.
/// </summary>
public sealed class NavigationService
{
    private readonly IAuthorizationService _authorization;
    private readonly List<MenuItem> _menu;
    private readonly Dictionary<string, RecordLinkRoute> _recordLinks = new(StringComparer.OrdinalIgnoreCase);

    public NavigationService(IEnumerable<INavigationContributor> contributors, IAuthorizationService authorization)
    {
        ArgumentNullException.ThrowIfNull(contributors);
        _authorization = authorization;

        var all = contributors.ToList();
        _menu = all.SelectMany(c => c.GetMenuItems())
            .OrderBy(i => i.Section)
            .ThenBy(i => i.Order)
            .ThenBy(i => i.Title, StringComparer.Ordinal)
            .ToList();

        foreach (var route in all.SelectMany(c => c.GetRecordLinks()))
        {
            if (!_recordLinks.TryAdd(route.RecordType, route))
            {
                throw new InvalidOperationException(
                    $"Record type '{route.RecordType}' is registered twice. Each record type belongs to one module.");
            }
        }
    }

    /// <summary>Menu entries the user may open, in display order.</summary>
    public async Task<IReadOnlyList<MenuItem>> GetVisibleMenuAsync(ClaimsPrincipal user)
    {
        var visible = new List<MenuItem>();
        foreach (var item in _menu)
        {
            if (item.Policy is null || (await _authorization.AuthorizeAsync(user, item.Policy)).Succeeded)
            {
                visible.Add(item);
            }
        }

        return visible;
    }

    /// <summary>The menu entry for the current page (same area and controller), if any.</summary>
    public MenuItem? FindCurrent(RouteData routeData)
    {
        ArgumentNullException.ThrowIfNull(routeData);
        var area = routeData.Values["area"] as string;
        var controller = routeData.Values["controller"] as string;
        return _menu.FirstOrDefault(item => IsMatch(item, area, controller));
    }

    public RecordLinkRoute? FindRecordLink(string recordType) => _recordLinks.GetValueOrDefault(recordType);

    public static bool IsMatch(MenuItem item, string? area, string? controller)
    {
        ArgumentNullException.ThrowIfNull(item);
        return string.Equals(item.Area ?? string.Empty, area ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            && string.Equals(item.Controller, controller, StringComparison.OrdinalIgnoreCase);
    }
}
