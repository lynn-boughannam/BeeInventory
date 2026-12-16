using Beesline.BeeSample.Samples;
using Beesline.BeeSample.Samples.Application.Locations;
using Beesline.BeeSample.Web.Areas.Samples.Models.Locations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Areas.Samples.Controllers;

/// <summary>
/// Locations &amp; Stock (FEATURE_STANDARD §3): the rack, read-only for the Admin and formulators. A drawer opens
/// with ?shelf=G1 (LOOK_AND_FEEL §4). Samples are moved from their own page.
/// </summary>
[Area(SamplesMenu.Area)]
[Authorize(Policy = SamplesPolicies.View)]
public sealed class LocationsController(IRackService rack) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? shelf, CancellationToken ct)
    {
        var model = (await rack.GetRackAsync(ct)).ToIndexViewModel(shelf, cell => Url.Action(nameof(Index), new { shelf = cell }));
        return View(model);
    }
}
