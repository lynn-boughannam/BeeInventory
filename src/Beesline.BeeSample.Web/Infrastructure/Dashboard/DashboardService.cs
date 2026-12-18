using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Beesline.BeeSample.Web.Infrastructure.Dashboard;

/// <summary>The dashboard's widgets, collected from every module's <see cref="IDashboardContributor"/>.</summary>
public sealed class DashboardService(IEnumerable<IDashboardContributor> contributors, IAuthorizationService authorization)
{
    private readonly List<DashboardWidget> _widgets = [.. contributors
        .SelectMany(c => c.GetWidgets())
        .OrderBy(w => w.Slot)
        .ThenBy(w => w.Order)
        .ThenBy(w => w.ViewComponent, StringComparer.Ordinal)];

    /// <summary>The widgets the user may see, in display order.</summary>
    public async Task<DashboardLayout> GetLayoutAsync(ClaimsPrincipal user)
    {
        var visible = new List<DashboardWidget>();
        foreach (var widget in _widgets)
        {
            if (widget.Policy is null || (await authorization.AuthorizeAsync(user, widget.Policy)).Succeeded)
            {
                visible.Add(widget);
            }
        }

        return new DashboardLayout(
            [.. visible.Where(w => w.Slot == DashboardSlot.Figures).Select(w => w.ViewComponent)],
            [.. visible.Where(w => w.Slot == DashboardSlot.Main).Select(w => w.ViewComponent)],
            [.. visible.Where(w => w.Slot == DashboardSlot.Side).Select(w => w.ViewComponent)]);
    }
}

/// <summary>View component names per slot, for Home/Index.</summary>
public sealed record DashboardLayout(IReadOnlyList<string> Figures, IReadOnlyList<string> Main, IReadOnlyList<string> Side)
{
    public bool IsEmpty => Figures.Count == 0 && Main.Count == 0 && Side.Count == 0;
}
