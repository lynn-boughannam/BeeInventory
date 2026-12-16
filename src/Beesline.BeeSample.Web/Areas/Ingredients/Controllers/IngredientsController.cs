using Beesline.BeeSample.Ingredients;
using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.Web.Areas.Ingredients.Models.Ingredients;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Areas.Ingredients.Controllers;

/// <summary>
/// The Ingredient List (FEATURE_STANDARD §3): bind, call the service, map, show or redirect. Nothing else.
/// Master data is deactivated, never deleted (requirements, decision 4).
/// </summary>
[Area(IngredientsMenu.Area)]
[Authorize(Policy = IngredientsPolicies.View)]
public sealed class IngredientsController(IIngredientService ingredients, IAuthorizationService authorization) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(IngredientListQuery query, CancellationToken ct) =>
        View(IngredientIndexViewModel.From(query, await ingredients.ListAsync(query, ct)));

    [HttpGet]
    public async Task<IActionResult> Grid(IngredientListQuery query, CancellationToken ct) =>
        PartialView("_Grid", IngredientIndexViewModel.From(query, await ingredients.ListAsync(query, ct)));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var result = await ingredients.GetAsync(id, ct);
        return result.IsSuccess ? await ShowDetailsAsync(result.Value) : NotFound();
    }

    [HttpGet]
    [Authorize(Policy = IngredientsPolicies.Edit)]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View(new IngredientFormViewModel().WithLookups(await ingredients.GetLookupsAsync(null, null, ct)));

    [HttpPost]
    [Authorize(Policy = IngredientsPolicies.Edit)]
    public async Task<IActionResult> Create(IngredientFormViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (ModelState.IsValid)
        {
            var result = await ingredients.CreateAsync(model.ToCreateCommand(), ct);
            if (result.IsSuccess)
            {
                TempData.Success($"{model.InciName} added to the Ingredient List.");
                return RedirectToAction(nameof(Details), new { id = result.Value });
            }

            ModelState.AddResult(result);
        }

        return View(model.WithLookups(await ingredients.GetLookupsAsync(model.ChemicalFamilyId, model.RegulatoryFunctionId, ct)));
    }

    [HttpGet]
    [Authorize(Policy = IngredientsPolicies.Edit)]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var result = await ingredients.GetAsync(id, ct);
        return result.IsSuccess
            ? View(result.Value.ToFormViewModel().WithLookups(
                await ingredients.GetLookupsAsync(result.Value.ChemicalFamilyId, result.Value.RegulatoryFunctionId, ct)))
            : NotFound();
    }

    [HttpPost]
    [Authorize(Policy = IngredientsPolicies.Edit)]
    public async Task<IActionResult> Edit(int id, IngredientFormViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (ModelState.IsValid)
        {
            var result = await ingredients.UpdateAsync(model.ToUpdateCommand(id), ct);
            if (result.IsSuccess)
            {
                TempData.Success($"Changes to {model.InciName} saved.");
                return RedirectToAction(nameof(Details), new { id });
            }

            if (IsNotFound(result))
            {
                return NotFound();
            }

            ModelState.AddResult(result);
        }

        model.Id = id;
        return View(model.WithLookups(await ingredients.GetLookupsAsync(model.ChemicalFamilyId, model.RegulatoryFunctionId, ct)));
    }

    [HttpPost]
    [Authorize(Policy = IngredientsPolicies.Edit)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken ct) =>
        await ChangeStatusAsync(id, await ingredients.DeactivateAsync(id, ct), "deactivated. It can't be picked for new samples or orders.", ct);

    [HttpPost]
    [Authorize(Policy = IngredientsPolicies.Edit)]
    public async Task<IActionResult> Reactivate(int id, CancellationToken ct) =>
        await ChangeStatusAsync(id, await ingredients.ReactivateAsync(id, ct), "reactivated.", ct);

    /// <summary>Success: back to Details with a toast. Failure: Details again, with the reason at the top.</summary>
    private async Task<IActionResult> ChangeStatusAsync(int id, Result result, string outcome, CancellationToken ct)
    {
        if (IsNotFound(result))
        {
            return NotFound();
        }

        var ingredient = await ingredients.GetAsync(id, ct);
        if (ingredient.IsFailure)
        {
            return NotFound();
        }

        if (result.IsSuccess)
        {
            TempData.Success($"{ingredient.Value.Code} {outcome}");
            return RedirectToAction(nameof(Details), new { id });
        }

        ModelState.AddResult(result);
        return await ShowDetailsAsync(ingredient.Value);
    }

    private async Task<IActionResult> ShowDetailsAsync(IngredientDetailsDto ingredient)
    {
        var canEdit = (await authorization.AuthorizeAsync(User, IngredientsPolicies.Edit)).Succeeded;
        return View(nameof(Details), ingredient.ToDetailsViewModel(canEdit));
    }

    private static bool IsNotFound(Result result) => result.Errors.Any(e => e.Type == ErrorType.NotFound);
}
