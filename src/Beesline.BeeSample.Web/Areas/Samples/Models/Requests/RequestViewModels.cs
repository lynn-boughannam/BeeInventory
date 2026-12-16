using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.TagHelpers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Requests;

/// <summary>Requests &amp; Checkouts: three sections, each a one-page grid.</summary>
public sealed class RequestsIndexViewModel
{
    /// <summary>The Admin sees everyone's and acts; a formulator sees their own.</summary>
    public required bool CanManage { get; init; }

    public required PagedResult<WaitingRequestRow> Waiting { get; init; }

    public required PagedResult<CheckedOutRow> Out { get; init; }

    public required PagedResult<AnsweredRequestRow> Answered { get; init; }
}

public sealed record WaitingRequestRow(
    int Id,
    string Asked,
    string RequestedBy,
    int SampleId,
    string SampleCode,
    string RmName,
    int Piece,
    string PieceText,
    bool PieceExpired,
    string Purpose);

public sealed record CheckedOutRow(
    int SampleId, string SampleCode, string RmName, int Piece, string PieceText, string HeldBy, string Out, BadgeTone? Tone);

public sealed record AnsweredRequestRow(
    string Answered, string RequestedBy, int SampleId, string SampleCode, string RmName, string Piece, string Used, string Outcome, BadgeTone Tone, string Note, string By);

/// <summary>A formulator asks for one in-stock piece, with an optional purpose.</summary>
public sealed class RequestPieceViewModel
{
    public int SampleId { get; set; }

    public int Piece { get; set; }

    [StringLength(200, ErrorMessage = "Shorten the purpose to 200 characters or fewer.")]
    [Display(Name = "Purpose", Description = "Optional. For example the trial or project it is for.")]
    public string? Purpose { get; set; }

    [BindNever]
    [ValidateNever]
    public string Code { get; set; } = string.Empty;

    [BindNever]
    [ValidateNever]
    public string RmName { get; set; } = string.Empty;

    [BindNever]
    [ValidateNever]
    public string PieceSummary { get; set; } = string.Empty;
}
