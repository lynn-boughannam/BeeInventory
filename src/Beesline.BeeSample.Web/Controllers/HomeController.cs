using Beesline.BeeSample.Web.Infrastructure.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Controllers;

/// <summary>Dashboard. Sign-in is required by the global [Authorize] filter.</summary>
public sealed class HomeController(DashboardService dashboard) : Controller
{
    public async Task<IActionResult> Index() => View(await dashboard.GetLayoutAsync(User));
}
