using Beesline.BeeSample.Samples;
using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Time;
using Beesline.BeeSample.Web.Areas.Samples.Models.Samples;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Areas.Samples.Controllers;

/// <summary>
/// The Sample Library (FEATURE_STANDARD §3): bind, call the service, map, show or redirect. Nothing else.
/// Samples are discarded and restored; only a sample with no history can be deleted (sample rules 4 and 7).
/// </summary>
[Area(SamplesMenu.Area)]
[Authorize(Policy = SamplesPolicies.View)]
public sealed class SamplesController(
    ISampleService samples, IRequestService requests, IAuthorizationService authorization, IClock clock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(SampleListQuery query, CancellationToken ct) =>
        View(SampleIndexViewModel.From(query, await samples.ListAsync(query, ct)));

    [HttpGet]
    public async Task<IActionResult> Grid(SampleListQuery query, CancellationToken ct) =>
        PartialView("_Grid", SampleIndexViewModel.From(query, await samples.ListAsync(query, ct)));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var result = await samples.GetAsync(id, ct);
        return result.IsSuccess ? await ShowDetailsAsync(result.Value) : NotFound();
    }

    [HttpGet]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View(new SampleFormViewModel().WithLookups(await samples.GetLookupsAsync(ct)));

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Create(SampleFormViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (ModelState.IsValid)
        {
            var result = await samples.CreateAsync(model.ToCreateCommand(), ct);
            if (result.IsSuccess)
            {
                TempData.Success($"{model.RmName} added to the Sample Library.");
                return RedirectToAction(nameof(Details), new { id = result.Value });
            }

            ModelState.AddResult(result);
        }

        return View(model.WithLookups(await samples.GetLookupsAsync(ct)));
    }

    [HttpGet]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var result = await samples.GetAsync(id, ct);
        return result.IsSuccess
            ? View(result.Value.ToFormViewModel().WithLookups(await samples.GetLookupsAsync(ct)))
            : NotFound();
    }

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Edit(int id, SampleFormViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (ModelState.IsValid)
        {
            var result = await samples.UpdateAsync(model.ToUpdateCommand(id), ct);
            if (result.IsSuccess)
            {
                TempData.Success($"Changes to {model.RmName} saved.");
                return RedirectToAction(nameof(Details), new { id });
            }

            if (IsNotFound(result))
            {
                return NotFound();
            }

            ModelState.AddResult(result);
        }

        model.Id = id;
        return View(model.WithLookups(await samples.GetLookupsAsync(ct)));
    }

    [HttpGet]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Receive(int id, CancellationToken ct)
    {
        var result = await samples.GetAsync(id, ct);
        return result.IsSuccess ? await ShowReceiveAsync(result.Value.ToReceiveViewModel(), preselect: true, ct) : NotFound();
    }

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Receive(int id, SampleReceiveViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (ModelState.IsValid)
        {
            var result = await samples.ReceiveAsync(model.ToReceiveCommand(id), ct);
            if (result.IsSuccess)
            {
                TempData.Success($"{BeeFormat.Weight(model.QuantityGrams)} g received for {model.Code} in {model.PieceCount} pieces.");
                return RedirectToAction(nameof(Details), new { id, tab = "stock" });
            }

            if (IsNotFound(result))
            {
                return NotFound();
            }

            ModelState.AddResult(result);
        }

        model.Id = id;
        return await ShowReceiveAsync(model, preselect: false, ct);
    }

    /// <summary>
    /// The shelf list is only needed on a sample's first delivery. The shelf plan's suggestion is chosen when
    /// the form opens; after a failed save the user's own choice is kept.
    /// </summary>
    private async Task<IActionResult> ShowReceiveAsync(SampleReceiveViewModel model, bool preselect, CancellationToken ct)
    {
        if (model.NeedsShelfLocation)
        {
            model.WithShelfChoices(await samples.GetShelfChoicesAsync(model.Id, ct), preselect);
        }

        return View(nameof(Receive), model);
    }

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Discard(int id, string? reason, CancellationToken ct) =>
        await AfterActionAsync(id, await samples.DiscardAsync(id, reason ?? string.Empty, ct), "discarded. It keeps all its history and can be restored.", ct);

    [HttpGet]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> CheckOut(int id, int piece, CancellationToken ct)
    {
        var model = new SampleCheckOutViewModel { Id = id, Piece = piece };
        return await ShowCheckOutAsync(model, opening: true, ct);
    }

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> CheckOut(int id, SampleCheckOutViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.Id = id;
        if (ModelState.IsValid)
        {
            var result = await samples.CheckOutAsync(model.ToCommand(), ct);
            if (result.IsSuccess)
            {
                return await PieceDoneAsync(id, $"Piece #{model.Piece} checked out to {model.Formulator}.", ct);
            }

            ModelState.AddResult(result);
        }

        return await ShowCheckOutAsync(model, opening: false, ct);
    }

    [HttpGet]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Return(int id, int piece, CancellationToken ct)
    {
        var model = new SampleReturnViewModel { Id = id, Piece = piece };
        return await ShowReturnAsync(model, opening: true, ct);
    }

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Return(int id, SampleReturnViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.Id = id;
        if (ModelState.IsValid)
        {
            var result = await samples.ReturnAsync(model.ToCommand(), ct);
            if (result.IsSuccess)
            {
                return await PieceDoneAsync(id, $"Piece #{model.Piece} returned, {BeeFormat.Weight(model.UsedGrams)} g used.", ct);
            }

            ModelState.AddResult(result);
        }

        return await ShowReturnAsync(model, opening: false, ct);
    }

    [HttpGet]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> DiscardPieces(int id, CancellationToken ct)
    {
        var sample = await samples.GetAsync(id, ct);
        return sample.IsSuccess ? View(new SampleDiscardPiecesViewModel().Fill(sample.Value, opening: true)) : NotFound();
    }

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> DiscardPieces(int id, SampleDiscardPiecesViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.Id = id;
        if (ModelState.IsValid)
        {
            var result = await samples.DiscardPiecesAsync(model.ToCommand(), ct);
            if (result.IsSuccess)
            {
                var count = model.PieceNumbers.Distinct().Count();
                return await PieceDoneAsync(id, count == 1 ? "1 piece discarded." : $"{count} pieces discarded.", ct);
            }

            ModelState.AddResult(result);
        }

        var sample = await samples.GetAsync(id, ct);
        return sample.IsSuccess ? View(model.Fill(sample.Value, opening: false)) : NotFound();
    }

    [HttpGet]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Move(int id, CancellationToken ct) =>
        await ShowMoveAsync(new SampleMoveViewModel { Id = id }, opening: true, ct);

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Move(int id, SampleMoveViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.Id = id;
        if (ModelState.IsValid)
        {
            var result = await samples.MoveAsync(model.ToCommand(), ct);
            if (result.IsSuccess)
            {
                var sample = await samples.GetAsync(id, ct);
                TempData.Success(sample.IsSuccess ? $"{sample.Value.Code} moved to {sample.Value.ShelfLocation}." : "Sample moved.");
                return RedirectToAction(nameof(Details), new { id, tab = "locations" });
            }

            if (IsNotFound(result))
            {
                return NotFound();
            }

            ModelState.AddResult(result);
        }

        return await ShowMoveAsync(model, opening: false, ct);
    }

    /// <summary>
    /// The shelf plan's suggestion is chosen when the form opens, unless the sample is already in its zone. A
    /// discarded or unshelved sample has nothing to move, so it goes back to its page.
    /// </summary>
    private async Task<IActionResult> ShowMoveAsync(SampleMoveViewModel model, bool opening, CancellationToken ct)
    {
        var sample = await samples.GetAsync(model.Id, ct);
        if (sample.IsFailure)
        {
            return NotFound();
        }

        if (!model.Fill(sample.Value, opening))
        {
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        model.WithShelfChoices(await samples.GetShelfChoicesAsync(model.Id, ct), preselect: opening, moving: true);
        return View(nameof(Move), model);
    }

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Restore(int id, CancellationToken ct) =>
        await AfterActionAsync(id, await samples.RestoreAsync(id, ct), "restored to the library.", ct);

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var sample = await samples.GetAsync(id, ct);
        if (sample.IsFailure)
        {
            return NotFound();
        }

        var result = await samples.DeleteAsync(id, ct);
        if (result.IsSuccess)
        {
            TempData.Success($"{sample.Value.Code} deleted permanently.");
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddResult(result);
        return await ShowDetailsAsync(sample.Value);
    }

    private async Task<IActionResult> ShowCheckOutAsync(SampleCheckOutViewModel model, bool opening, CancellationToken ct)
    {
        var sample = await samples.GetAsync(model.Id, ct);
        return sample.IsSuccess && model.Fill(sample.Value, await samples.GetFormulatorsAsync(ct), Today, opening)
            ? View(nameof(CheckOut), model)
            : NotFound();
    }

    private async Task<IActionResult> ShowReturnAsync(SampleReturnViewModel model, bool opening, CancellationToken ct)
    {
        var sample = await samples.GetAsync(model.Id, ct);
        return sample.IsSuccess && model.Fill(sample.Value, Today, opening) ? View(nameof(Return), model) : NotFound();
    }

    /// <summary>After a piece action: the sample's Stock tab with a toast.</summary>
    private async Task<IActionResult> PieceDoneAsync(int id, string message, CancellationToken ct)
    {
        var sample = await samples.GetAsync(id, ct);
        TempData.Success(sample.IsSuccess ? $"{sample.Value.Code}: {message}" : message);
        return RedirectToAction(nameof(Details), new { id, tab = "stock" });
    }

    private DateOnly Today => DateOnly.FromDateTime(clock.UtcNow);

    /// <summary>Success: back to Details with a toast. Failure: Details again, with the reason at the top.</summary>
    private async Task<IActionResult> AfterActionAsync(int id, Result result, string outcome, CancellationToken ct)
    {
        if (IsNotFound(result))
        {
            return NotFound();
        }

        var sample = await samples.GetAsync(id, ct);
        if (sample.IsFailure)
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData.Success($"{sample.Value.Code} {outcome}");
            return RedirectToAction(nameof(Details), new { id });
        }

        ModelState.AddResult(result);
        return await ShowDetailsAsync(sample.Value);
    }

    private async Task<IActionResult> ShowDetailsAsync(SampleDetailsDto sample)
    {
        var canManage = (await authorization.AuthorizeAsync(User, SamplesPolicies.Manage)).Succeeded;
        var canRequest = (await authorization.AuthorizeAsync(User, SamplesPolicies.Request)).Succeeded;
        var pending = await requests.GetPendingAsync(sample.Id, HttpContext.RequestAborted);
        return View(nameof(Details), sample.ToDetailsViewModel(canManage, Today, pending, canRequest));
    }

    private static bool IsNotFound(Result result) => result.Errors.Any(e => e.Type == ErrorType.NotFound);
}
