using System.Globalization;
using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Requests;

/// <summary>DTO → view model and view model → command, written out by hand (AI_GUIDELINES §7).</summary>
public static class RequestViewModelMappings
{
    public static RequestsIndexViewModel ToIndexViewModel(this RequestsOverviewDto dto, bool canManage)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new RequestsIndexViewModel
        {
            CanManage = canManage,
            Waiting = OnePage(dto.Waiting.Select(r => new WaitingRequestRow(
                r.Id,
                BeeFormat.Date(r.RequestedOn),
                r.RequestedBy,
                r.SampleId,
                r.SampleCode,
                r.RmName,
                r.PieceNumber,
                $"#{Number(r.PieceNumber)} · {BeeFormat.Weight(r.RemainingGrams)} g left",
                r.PieceExpired,
                r.Purpose ?? BeeFormat.Missing))),
            Out = OnePage(dto.Out.Select(p => new CheckedOutRow(
                p.SampleId,
                p.SampleCode,
                p.RmName,
                p.PieceNumber,
                $"#{Number(p.PieceNumber)} · {BeeFormat.Weight(p.RemainingGrams)} g",
                p.HeldBy,
                OutText(p),
                p.IsOverdue ? BadgeTone.Danger : p.IsLate ? BadgeTone.Warning : null))),
            Answered = OnePage(dto.Answered.Select(r =>
            {
                var (outcome, tone) = r.Status switch
                {
                    PieceRequestStatus.Returned => ("Given and returned", BadgeTone.Success),
                    PieceRequestStatus.Given => ("Given", BadgeTone.Info),
                    PieceRequestStatus.Rejected => ("Rejected", BadgeTone.Danger),
                    _ => ("Cancelled", BadgeTone.Neutral),
                };
                return new AnsweredRequestRow(
                    BeeFormat.Date(r.AnsweredOn),
                    r.RequestedBy,
                    r.SampleId,
                    r.SampleCode,
                    r.RmName,
                    $"#{Number(r.PieceNumber)}",
                    BeeFormat.Weight(r.UsedGrams),
                    outcome,
                    tone,
                    r.Reason ?? r.Purpose ?? BeeFormat.Missing,
                    r.AnsweredBy ?? BeeFormat.Missing);
            })),
        };
    }

    /// <summary>"17 days out — overdue", "12 days out", or "since 10-Dec-2026" (current rule 1).</summary>
    public static string OutText(CheckedOutPieceDto piece)
    {
        ArgumentNullException.ThrowIfNull(piece);
        return piece.IsOverdue
            ? string.Create(CultureInfo.InvariantCulture, $"{piece.DaysOut} days out — overdue")
            : piece.IsLate
                ? string.Create(CultureInfo.InvariantCulture, $"{piece.DaysOut} days out")
                : $"since {BeeFormat.Date(piece.HeldSince)}";
    }

    /// <summary>Fills what the request form shows. Returns false when the sample has no such piece.</summary>
    public static bool Fill(this RequestPieceViewModel model, SampleDetailsDto dto)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(dto);
        var piece = dto.Pieces.FirstOrDefault(p => p.Number == model.Piece);
        if (piece is null)
        {
            return false;
        }

        model.SampleId = dto.Id;
        model.Code = dto.Code;
        model.RmName = dto.RmName;
        model.PieceSummary =
            $"Piece #{Number(piece.Number)} · {BeeFormat.Weight(piece.RemainingGrams)} g · serial {piece.SerialNumber} · expires {BeeFormat.Date(piece.ExpiresOn)}";
        return true;
    }

    public static RequestPieceCommand ToCommand(this RequestPieceViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new RequestPieceCommand(model.SampleId, model.Piece, model.Purpose);
    }

    private static PagedResult<T> OnePage<T>(IEnumerable<T> rows)
    {
        var items = rows.ToList();
        return new PagedResult<T>(items, items.Count, 1, Math.Max(items.Count, 1));
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
