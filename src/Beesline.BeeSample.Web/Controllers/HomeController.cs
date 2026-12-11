using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Controllers;

/// <summary>Dashboard. Sign-in is required by the global [Authorize] filter.</summary>
public sealed class HomeController : Controller
{
    public IActionResult Index() => View();
}
