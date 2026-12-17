using System.Globalization;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>Piece forms: DTO → view model and view model → command, written out by hand (AI_GUIDELINES §7).</summary>
public static class SamplePieceMappings
{
    /// <summary>
    /// Fills what the checkout form shows. With <paramref name="opening"/>, also the starting values: today's date
    /// and the sample's concurrency token. Returns false when the sample has no such piece.
    /// </summary>
    public static bool Fill(
        this SampleCheckOutViewModel model, SampleDetailsDto dto, IReadOnlyList<string> formulators, DateOnly today, bool opening)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(dto);
        ArgumentNullException.ThrowIfNull(formulators);
        var piece = dto.Pieces.FirstOrDefault(p => p.Number == model.Piece);
        if (piece is null)
        {
            return false;
        }

        FillSample(model, dto, opening);
        if (opening)
        {
            model.CheckedOutOn = today;
        }

        model.PieceSummary = Describe(piece);
        model.ExpiredWarning = piece.ExpiresOn < (model.CheckedOutOn ?? today)
            ? $"Piece #{Number(piece.Number)} expired on {BeeFormat.Date(piece.ExpiresOn)}. To issue it anyway, give a reason."
            : null;
        model.Formulators = [.. formulators.Select(f => new SelectListItem(f, f))];
        return true;
    }

    public static CheckOutPieceCommand ToCommand(this SampleCheckOutViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new CheckOutPieceCommand
        {
            SampleId = model.Id,
            RowVersion = SampleViewModelMappings.DecodeRowVersion(model.RowVersion),
            PieceNumber = model.Piece,
            Formulator = model.Formulator ?? string.Empty,
            CheckedOutOn = model.CheckedOutOn.GetValueOrDefault(),
            ExpiredReason = model.ExpiredReason,
        };
    }

    /// <summary>Fills what the return form shows. Returns false when the sample has no such piece.</summary>
    public static bool Fill(this SampleReturnViewModel model, SampleDetailsDto dto, DateOnly today, bool opening)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(dto);
        var piece = dto.Pieces.FirstOrDefault(p => p.Number == model.Piece);
        if (piece is null)
        {
            return false;
        }

        FillSample(model, dto, opening);
        if (opening)
        {
            model.ReturnedOn = today;
        }

        var holder = piece.HeldBy is null
            ? "not checked out"
            : $"with {piece.HeldBy} since {BeeFormat.Date(piece.HeldSince)}";
        model.PieceSummary = $"Piece #{Number(piece.Number)} · {holder} · {BeeFormat.Weight(piece.RemainingGrams)} g left";
        model.RemainingGrams = piece.RemainingGrams;
        return true;
    }

    public static ReturnPieceCommand ToCommand(this SampleReturnViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new ReturnPieceCommand
        {
            SampleId = model.Id,
            RowVersion = SampleViewModelMappings.DecodeRowVersion(model.RowVersion),
            PieceNumber = model.Piece,
            ReturnedOn = model.ReturnedOn.GetValueOrDefault(),
            UsedGrams = model.UsedGrams.GetValueOrDefault(),
        };
    }

    /// <summary>Fills the list of in-stock pieces to choose from, oldest first.</summary>
    public static SampleDiscardPiecesViewModel Fill(this SampleDiscardPiecesViewModel model, SampleDetailsDto dto, bool opening)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(dto);
        FillSample(model, dto, opening);
        model.InStock = [.. dto.Pieces
            .Where(p => p.State == PieceState.InStock)
            .Select(p => new SelectListItem(Describe(p), Number(p.Number)))];
        return model;
    }

    public static DiscardPiecesCommand ToCommand(this SampleDiscardPiecesViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new DiscardPiecesCommand
        {
            SampleId = model.Id,
            RowVersion = SampleViewModelMappings.DecodeRowVersion(model.RowVersion),
            PieceNumbers = model.PieceNumbers,
            Reason = model.Reason ?? string.Empty,
        };
    }

    private static void FillSample(SamplePieceFormViewModel model, SampleDetailsDto dto, bool opening)
    {
        model.Id = dto.Id;
        model.Code = dto.Code;
        model.RmName = dto.RmName;
        if (opening)
        {
            model.RowVersion = Convert.ToBase64String(dto.RowVersion);
        }
    }

    private static string Describe(SamplePieceDto p) =>
        $"Piece #{Number(p.Number)} · {BeeFormat.Weight(p.RemainingGrams)} g · serial {p.SerialNumber} · batch {p.Batch} · expires {BeeFormat.Date(p.ExpiresOn)}";

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Fills what the Move form shows. False when the sample can't be moved from here: discarded or not shelved yet.
    /// </summary>
    public static bool Fill(this SampleMoveViewModel model, SampleDetailsDto dto, bool opening)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(dto);
        model.Code = dto.Code;
        model.RmName = dto.RmName;
        model.CurrentLocation = dto.ShelfLocation ?? string.Empty;
        if (opening)
        {
            model.RowVersion = Convert.ToBase64String(dto.RowVersion);
        }

        return dto.Status == SampleStatus.Active && dto.ShelfLocation is not null;
    }

    public static MoveSampleCommand ToCommand(this SampleMoveViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new MoveSampleCommand
        {
            SampleId = model.Id,
            RowVersion = SampleViewModelMappings.DecodeRowVersion(model.RowVersion),
            ShelfLocation = model.ShelfLocation ?? string.Empty,
            Reason = model.Reason ?? string.Empty,
        };
    }
}
