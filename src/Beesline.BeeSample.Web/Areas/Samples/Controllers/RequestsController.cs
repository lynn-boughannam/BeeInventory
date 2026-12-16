using Beesline.BeeSample.Samples;
using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.Web.Areas.Samples.Models.Requests;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Areas.Samples.Controllers;

/// <summary>
/// Requests &amp; Checkouts (FEATURE_STANDARD §3): formulators ask for a piece and cancel their own requests;
/// the Admin gives or rejects. Returns are logged on the sample's Return form, which closes the request.
/// </summary>
[Area(SamplesMenu.Area)]
[Authorize(Policy = SamplesPolicies.View)]
public sealed class RequestsController(IRequestService requests, ISampleService samples, IAuthorizationService authorization) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) => await ShowIndexAsync(ct);

    [HttpGet]
    [Authorize(Policy = SamplesPolicies.Request)]
    public async Task<IActionResult> Create(int sampleId, int piece, CancellationToken ct)
    {
        var model = new RequestPieceViewModel { SampleId = sampleId, Piece = piece };
        return await ShowCreateAsync(model, ct);
    }

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Request)]
    public async Task<IActionResult> Create(RequestPieceViewModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (ModelState.IsValid)
        {
            var result = await requests.RequestAsync(model.ToCommand(), ct);
            if (result.IsSuccess)
            {
                var sample = await samples.GetAsync(model.SampleId, ct);
                TempData.Success($"Piece #{model.Piece} of {(sample.IsSuccess ? sample.Value.Code : "the sample")} requested. An Admin will hand it over.");
                return RedirectToAction(nameof(Index));
            }

            if (result.Errors.Any(e => e.Type == ErrorType.NotFound))
            {
                return NotFound();
            }

            ModelState.AddResult(result);
        }

        return await ShowCreateAsync(model, ct);
    }

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Give(int id, string? reason, CancellationToken ct) =>
        await AfterAnswerAsync(await requests.GiveAsync(id, reason, ct), $"Request #{id} given: the piece is checked out.", ct);

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Manage)]
    public async Task<IActionResult> Reject(int id, string? reason, CancellationToken ct) =>
        await AfterAnswerAsync(await requests.RejectAsync(id, reason ?? string.Empty, ct), $"Request #{id} rejected.", ct);

    [HttpPost]
    [Authorize(Policy = SamplesPolicies.Request)]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct) =>
        await AfterAnswerAsync(await requests.CancelAsync(id, ct), $"Request #{id} cancelled.", ct);

    /// <summary>Success: back to the list with a toast. Failure: the list again, with the reason at the top.</summary>
    private async Task<IActionResult> AfterAnswerAsync(Result result, string done, CancellationToken ct)
    {
        if (result.IsSuccess)
        {
            TempData.Success(done);
            return RedirectToAction(nameof(Index));
        }

        if (result.Errors.Any(e => e.Type == ErrorType.NotFound))
        {
            return NotFound();
        }

        if (result.Errors.Any(e => e.Type == ErrorType.Forbidden))
        {
            return Forbid();
        }

        ModelState.AddResult(result);
        return await ShowIndexAsync(ct);
    }

    private async Task<IActionResult> ShowIndexAsync(CancellationToken ct)
    {
        var canManage = (await authorization.AuthorizeAsync(User, SamplesPolicies.Manage)).Succeeded;
        return View(nameof(Index), (await requests.GetOverviewAsync(canManage, ct)).ToIndexViewModel(canManage));
    }

    private async Task<IActionResult> ShowCreateAsync(RequestPieceViewModel model, CancellationToken ct)
    {
        var sample = await samples.GetAsync(model.SampleId, ct);
        return sample.IsSuccess && model.Fill(sample.Value) ? View(nameof(Create), model) : NotFound();
    }
}
