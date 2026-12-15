using Beesline.BeeSample.MasterData;
using Beesline.BeeSample.MasterData.Application.ReferenceLists;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.Web.Areas.MasterData.Models.ReferenceLists;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Areas.MasterData.Controllers;

/// <summary>
/// The Reference Lists screen (FEATURE_STANDARD §3): bind, call the service, map, show or redirect. An entry is only a
/// name, so there is no Details page: Add, Rename and the status changes return to the list.
/// </summary>
[Area(MasterDataMenu.Area)]
[Authorize(Policy = MasterDataPolicies.ManageLists)]
public sealed class ReferenceListsController(IListEntryService entries) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ListEntryListQuery query, CancellationToken ct) =>
        View(ListEntryIndexViewModel.From(query, await entries.ListAsync(query, ct)));

    [HttpGet]
    public async Task<IActionResult> Grid(ListEntryListQuery query, CancellationToken ct) =>
        PartialView("_Grid", ListEntryIndexViewModel.From(query, await entries.ListAsync(query, ct)));

    [HttpGet]
    public IActionResult Create(ReferenceList? list) =>
        View(new ListEntryFormViewModel { List = new ListEntryListQuery { List = list }.SafeList });

    [HttpPost]
    public async Task<IActionResult> Create(ListEntryFormViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (ModelState.IsValid)
        {
            var result = await entries.CreateAsync(model.ToCreateCommand(), ct);
            if (result.IsSuccess)
            {
                TempData.Success($"{model.Name?.Trim()} added to {model.List.Title().ToLowerInvariant()}.");
                return BackToList(model.List);
            }

            ModelState.AddResult(result);
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, ReferenceList list, CancellationToken ct)
    {
        var result = await entries.GetAsync(list, id, ct);
        return result.IsSuccess ? View(result.Value.ToFormViewModel()) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ListEntryFormViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (ModelState.IsValid)
        {
            var result = await entries.UpdateAsync(model.ToUpdateCommand(id), ct);
            if (result.IsSuccess)
            {
                TempData.Success($"Renamed to {model.Name?.Trim()}. Every record that uses it shows the new name.");
                return BackToList(model.List);
            }

            if (IsNotFound(result))
            {
                return NotFound();
            }

            ModelState.AddResult(result);
        }

        model.Id = id;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Deactivate(int id, ReferenceList list, CancellationToken ct) =>
        await ChangeStatusAsync(list, await entries.DeactivateAsync(list, id, ct), "deactivated. It stays on existing records but can't be picked for new ones.", ct);

    [HttpPost]
    public async Task<IActionResult> Reactivate(int id, ReferenceList list, CancellationToken ct) =>
        await ChangeStatusAsync(list, await entries.ReactivateAsync(list, id, ct), "reactivated.", ct);

    /// <summary>Success: back to the list with a toast. Failure: the list again, with the reason at the top.</summary>
    private async Task<IActionResult> ChangeStatusAsync(ReferenceList list, Result result, string outcome, CancellationToken ct)
    {
        if (IsNotFound(result))
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData.Success($"The {list.Entry()} was {outcome}");
            return BackToList(list);
        }

        ModelState.AddResult(result);
        var query = new ListEntryListQuery { List = list };
        return View(nameof(Index), ListEntryIndexViewModel.From(query, await entries.ListAsync(query, ct)));
    }

    private RedirectToActionResult BackToList(ReferenceList list) =>
        RedirectToAction(nameof(Index), new { list = list == ReferenceListNames.Default ? (ReferenceList?)null : list });

    private static bool IsNotFound(Result result) => result.Errors.Any(e => e.Type == ErrorType.NotFound);
}
