namespace Beesline.BeeSample.Web.Infrastructure.Dashboard;

/// <summary>
/// Implemented once per module ({Module}Dashboard.cs), next to its menu. Each widget is a view component that
/// draws one part of the dashboard; the dashboard shows the ones the signed-in user's role allows.
/// </summary>
public interface IDashboardContributor
{
    IEnumerable<DashboardWidget> GetWidgets();
}

/// <summary>Where a widget sits on the dashboard.</summary>
public enum DashboardSlot
{
    /// <summary>The row of KPI tiles at the top. The widget draws only &lt;kpi-tile&gt; elements.</summary>
    Figures,

    /// <summary>The wide column.</summary>
    Main,

    /// <summary>The narrow column beside it.</summary>
    Side,
}

/// <summary>A view component drawn on the dashboard. <see cref="Policy"/> null means every signed-in user.</summary>
public sealed record DashboardWidget(string ViewComponent, DashboardSlot Slot, int Order)
{
    public string? Policy { get; init; }
}
