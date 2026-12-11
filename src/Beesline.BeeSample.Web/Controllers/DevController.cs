using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.Models.Dev;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Controllers;

/// <summary>
/// The UI Kit (LOOK_AND_FEEL §3): every shared component on demo data, for review and as a reference.
/// Development only; nothing is stored.
/// </summary>
[AllowAnonymous]
[DevelopmentOnly]
[Route("Dev/UiKit")]
public sealed class DevController : Controller
{
    [HttpGet("")]
    public IActionResult UiKit([FromQuery] ListQuery query, [FromQuery] string? category) =>
        View(BuildModel(query, category, new DemoSampleForm()));

    [HttpPost("")]
    public IActionResult UiKit([Bind(Prefix = nameof(UiKitViewModel.Form))] DemoSampleForm form)
    {
        ArgumentNullException.ThrowIfNull(form);

        var taken = DemoData.Samples[0];
        var code = form.Code?.Trim();
        if (string.Equals(code, taken.Code, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                $"{nameof(UiKitViewModel.Form)}.{nameof(DemoSampleForm.Code)}",
                $"{taken.Code} is already used by {taken.Name}. Enter another code.");
        }

        if (!ModelState.IsValid)
        {
            return View(BuildModel(new ListQuery(), category: null, form));
        }

        TempData.Success($"Sample {code!.ToUpperInvariant()} saved. This is a demo, so nothing was stored.");
        return RedirectToAction(nameof(UiKit));
    }

    [HttpPost("Toast")]
    public IActionResult Toast()
    {
        TempData.Success("Ingredient INCI0042 saved.");
        return RedirectToAction(nameof(UiKit));
    }

    [HttpGet("Samples/{id:int}")]
    public IActionResult Sample(int id) => DemoData.Find(id) is { } sample ? View(sample) : NotFound();

    [HttpPost("Samples/{id:int}/Reject")]
    public IActionResult Reject(int id, string? reason)
    {
        if (DemoData.Find(id) is not { } sample)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            ModelState.AddModelError(string.Empty, "Enter a reason for rejecting the request, then reject it again.");
            return View(nameof(Sample), sample);
        }

        TempData.Success($"Request for {sample.Code} rejected. This is a demo, so nothing was changed.");
        return RedirectToAction(nameof(Sample), new { id });
    }

    [HttpPost("Samples/{id:int}/Delete")]
    public IActionResult Delete(int id)
    {
        if (DemoData.Find(id) is not { } sample)
        {
            return NotFound();
        }

        TempData.Success($"{sample.Code} deleted. This is a demo, so nothing was removed.");
        return RedirectToAction(nameof(UiKit));
    }

    private static UiKitViewModel BuildModel(ListQuery query, string? category, DemoSampleForm form)
    {
        IEnumerable<DemoSample> rows = DemoData.Samples;
        if (!string.IsNullOrWhiteSpace(category))
        {
            rows = rows.Where(r => string.Equals(r.Category, category, StringComparison.OrdinalIgnoreCase));
        }

        if (query.SearchTerm is { } term)
        {
            rows = rows.Where(r =>
                r.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || r.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || r.Supplier.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        rows = query.Sort?.ToUpperInvariant() switch
        {
            "NAME" => OrderRows(rows, r => r.Name, query.Desc),
            "REMAINING" => OrderRows(rows, r => r.RemainingGrams ?? -1m, query.Desc),
            "EXPIRES" => OrderRows(rows, r => r.ExpiresOn ?? DateOnly.MaxValue, query.Desc),
            _ => OrderRows(rows, r => r.Code, query.Sort is not null && query.Desc),
        };

        var all = rows.ToList();
        var pageSize = query.SafePageSize;
        var lastPage = Math.Max(1, (all.Count + pageSize - 1) / pageSize);
        var page = Math.Min(query.SafePage, lastPage);
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return new UiKitViewModel
        {
            Query = query,
            Samples = new PagedResult<DemoSample>(items, all.Count, page, pageSize),
            Category = category,
            Categories = DemoData.Categories.Select(c => new SelectListItem(c, c)).ToList(),
            Form = form,
            Featured = DemoData.Samples[0],
        };
    }

    private static IEnumerable<DemoSample> OrderRows<TKey>(IEnumerable<DemoSample> rows, Func<DemoSample, TKey> key, bool descending) =>
        descending ? rows.OrderByDescending(key) : rows.OrderBy(key);
}
