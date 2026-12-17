using Beesline.BeeSample.Samples;
using Beesline.BeeSample.Samples.Application.Reports;
using Beesline.BeeSample.SharedKernel.Time;
using Beesline.BeeSample.Web.Areas.Samples.Models.Reports;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Areas.Samples.Controllers;

/// <summary>
/// The Sample Library reports, for the Admin only. Filters live in the query string so a report can be shared as
/// a link. Stage A has the Expiry report; Library status and Category deep-dive follow.
/// </summary>
[Area(SamplesMenu.Area)]
[Authorize(Policy = SamplesPolicies.Reports)]
public sealed class ReportsController(IReportService reports, IClock clock) : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Expiry));

    [HttpGet]
    public async Task<IActionResult> Expiry([FromQuery] ExpiryReportFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var thisYear = clock.UtcNow.Year;
        filter.SplitYear ??= thisYear;
        if (!ModelState.IsValid)
        {
            return View(new ExpiryReportViewModel { Filter = filter });
        }

        var result = await reports.GetExpiryAsync(filter.ToQuery(thisYear), ct);
        if (result.IsFailure)
        {
            ModelState.AddResult(result, nameof(ExpiryReportViewModel.Filter));
            return View(new ExpiryReportViewModel { Filter = filter });
        }

        return View(new ExpiryReportViewModel { Filter = filter, Report = result.Value.ToPage() });
    }
}
