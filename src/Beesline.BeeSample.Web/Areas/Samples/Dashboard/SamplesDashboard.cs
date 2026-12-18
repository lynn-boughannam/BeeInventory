using Beesline.BeeSample.Samples;
using Beesline.BeeSample.Web.Areas.Samples.Models.Dashboard;
using Beesline.BeeSample.Web.Infrastructure.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Areas.Samples.Dashboard;

/// <summary>The Samples module's part of the dashboard.</summary>
public sealed class SamplesDashboard : IDashboardContributor
{
    public IEnumerable<DashboardWidget> GetWidgets() =>
    [
        new DashboardWidget(SamplesFiguresViewComponent.Name, DashboardSlot.Figures, 10) { Policy = SamplesPolicies.View },
        new DashboardWidget(SamplesCheckedOutViewComponent.Name, DashboardSlot.Main, 10) { Policy = SamplesPolicies.View },
        new DashboardWidget(SamplesActivityViewComponent.Name, DashboardSlot.Main, 20) { Policy = SamplesPolicies.Manage },
        new DashboardWidget(SamplesStockViewComponent.Name, DashboardSlot.Side, 10) { Policy = SamplesPolicies.View },
    ];
}

/// <summary>Base of the Samples widgets: each draws its partial from Areas/Samples/Views/Dashboard.</summary>
public abstract class SamplesWidgetViewComponent(SamplesDashboardData data, string partial) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() =>
        View<SamplesDashboardViewModel>($"~/Areas/Samples/Views/Dashboard/{partial}.cshtml", await data.GetAsync(UserClaimsPrincipal, HttpContext.RequestAborted));
}

/// <summary>Active, zero stock, discarded, requests waiting and pieces out.</summary>
public sealed class SamplesFiguresViewComponent(SamplesDashboardData data) : SamplesWidgetViewComponent(data, "_Figures")
{
    public const string Name = "SamplesFigures";
}

/// <summary>Who has what: pieces out with formulators.</summary>
public sealed class SamplesCheckedOutViewComponent(SamplesDashboardData data) : SamplesWidgetViewComponent(data, "_CheckedOut")
{
    public const string Name = "SamplesCheckedOut";
}

/// <summary>The latest history entries across the library (Admin).</summary>
public sealed class SamplesActivityViewComponent(SamplesDashboardData data) : SamplesWidgetViewComponent(data, "_Activity")
{
    public const string Name = "SamplesActivity";
}

/// <summary>Stock health and samples by category.</summary>
public sealed class SamplesStockViewComponent(SamplesDashboardData data) : SamplesWidgetViewComponent(data, "_Stock")
{
    public const string Name = "SamplesStock";
}
