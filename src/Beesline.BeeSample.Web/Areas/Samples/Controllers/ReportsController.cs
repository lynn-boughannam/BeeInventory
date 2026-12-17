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
/// a link: Library status, Expiry and Category deep-dive.
/// </summary>
[Area(SamplesMenu.Area)]
[Authorize(Policy = SamplesPolicies.Reports)]
public sealed class ReportsController(IReportService reports, IClock clock) : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Library));

    [HttpGet]
    public async Task<IActionResult> Library(CancellationToken ct) =>
        View((await reports.GetLibraryStatusAsync(ct)).ToViewModel());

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

    [HttpGet]
    public async Task<IActionResult> Category([FromQuery] CategoryReportFilter filter, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        filter.WithDefaults();
        if (!ModelState.IsValid)
        {
            return View(new CategoryReportViewModel { Filter = filter });
        }

        var result = await reports.GetCategoryAsync(filter.ToQuery(), ct);
        if (result.IsFailure)
        {
            ModelState.AddResult(result, nameof(CategoryReportViewModel.Filter));
            return View(new CategoryReportViewModel { Filter = filter });
        }

        return View(new CategoryReportViewModel { Filter = filter, Report = result.Value.ToPage() });
    }
}
