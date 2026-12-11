using Beesline.BeeSample.SharedKernel.Navigation;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Infrastructure.Navigation;

public sealed record SidebarLink(string Title, string Icon, string Url, bool IsActive);

public sealed class SidebarGroup(string? title, string? icon, MenuSection section)
{
    public string? Title { get; } = title;

    public string? Icon { get; } = icon;

    public MenuSection Section { get; } = section;

    public List<SidebarLink> Links { get; } = [];

    public bool IsActive => Links.Exists(l => l.IsActive);

    public string Id => "nav-" + string.Concat((Title ?? "main").ToLowerInvariant().Where(char.IsLetterOrDigit));
}

/// <summary>Sidebar built from the registered menu entries, filtered by the user's permissions.</summary>
public sealed class SidebarViewComponent(NavigationService navigation) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var area = RouteData.Values["area"] as string;
        var controller = RouteData.Values["controller"] as string;
        var groups = new List<SidebarGroup>();

        foreach (var item in await navigation.GetVisibleMenuAsync(UserClaimsPrincipal))
        {
            var url = Url.Action(item.Action, item.Controller, new { area = item.Area ?? string.Empty }) ?? "#";
            var link = new SidebarLink(item.Title, item.Icon, url, NavigationService.IsMatch(item, area, controller));

            var group = item.Group is null
                ? null
                : groups.Find(g => g.Title == item.Group && g.Section == item.Section);
            if (group is null)
            {
                group = new SidebarGroup(item.Group, item.GroupIcon, item.Section);
                groups.Add(group);
            }

            group.Links.Add(link);
        }

        return View(groups);
    }
}
