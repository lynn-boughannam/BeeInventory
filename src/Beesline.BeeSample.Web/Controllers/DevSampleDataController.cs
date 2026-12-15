using Beesline.BeeSample.SharedKernel.Persistence;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Controllers;

/// <summary>
/// Fills a developer's own empty local database with invented data, module by module (master data first).
/// Development only; the data is never in a migration, so it can't reach Dev, Staging or Live.
/// </summary>
[AllowAnonymous]
[DevelopmentOnly]
[Route("Dev/SampleData")]
public sealed class DevSampleDataController(IEnumerable<IDevSampleData> modules) : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();

    [HttpPost("")]
    public async Task<IActionResult> Add(CancellationToken ct)
    {
        var outcomes = new List<string>();
        foreach (var module in modules.OrderBy(m => m.Order))
        {
            outcomes.Add(await module.AddAsync(ct));
        }

        TempData.Success(string.Join(" ", outcomes));
        return RedirectToAction(nameof(Index));
    }
}
