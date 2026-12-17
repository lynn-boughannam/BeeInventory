using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>
/// What the piece forms show about the sample and piece. Filled from the service on every display, never posted,
/// so a failed save shows the piece as it is now.
/// </summary>
public abstract class SamplePieceFormViewModel
{
    public int Id { get; set; }

    /// <summary>The sample's concurrency token when the form opened, base64.</summary>
    public string? RowVersion { get; set; }

    [BindNever]
    [ValidateNever]
    public string Code { get; set; } = string.Empty;

    [BindNever]
    [ValidateNever]
    public string RmName { get; set; } = string.Empty;
}

/// <summary>Check out one in-stock piece to a formulator (workflow action, FEATURE_STANDARD §3).</summary>
public sealed class SampleCheckOutViewModel : SamplePieceFormViewModel
{
    public int Piece { get; set; }

    /// <summary>"Piece #3 · 25.00 g · serial SN-26-0021 · batch B-2274 · expires 23-Nov-2026".</summary>
    [BindNever]
    [ValidateNever]
    public string PieceSummary { get; set; } = string.Empty;

    /// <summary>Set when the piece is past its expiry today, so the form asks for a reason up front (D5).</summary>
    [BindNever]
    [ValidateNever]
    public string? ExpiredWarning { get; set; }

    [Required(ErrorMessage = "Choose who takes the piece.")]
    [Display(Name = "Formulator")]
    public string? Formulator { get; set; }

    [Required(ErrorMessage = "Enter the checkout date.")]
    [Display(Name = "Checkout date", Description = "Can be backdated, not in the future.")]
    public DateOnly? CheckedOutOn { get; set; }

    [DataType(DataType.MultilineText)]
    [StringLength(500, ErrorMessage = "Shorten the reason to 500 characters or fewer.")]
    [Display(Name = "Reason to issue expired stock", Description = "Kept in the sample's history.")]
    public string? ExpiredReason { get; set; }

    [BindNever]
    [ValidateNever]
    public IReadOnlyList<SelectListItem> Formulators { get; set; } = [];
}

/// <summary>Take a checked-out piece back and log the grams used.</summary>
public sealed class SampleReturnViewModel : SamplePieceFormViewModel
{
    public int Piece { get; set; }

    /// <summary>"Piece #2 · with Rina Takeda since 18-Jul-2026 · 18.40 g left".</summary>
    [BindNever]
    [ValidateNever]
    public string PieceSummary { get; set; } = string.Empty;

    /// <summary>What the piece had left when it went out, for the running "left after return" line.</summary>
    [BindNever]
    [ValidateNever]
    public decimal RemainingGrams { get; set; }

    [Required(ErrorMessage = "Enter the return date.")]
    [Display(Name = "Return date", Description = "The day it actually came back. Can be backdated, not in the future.")]
    public DateOnly? ReturnedOn { get; set; }

    [Required(ErrorMessage = "Enter the grams used, or 0 if it came back untouched.")]
    [Range(typeof(decimal), "0", "100000000", ErrorMessage = "Enter the grams used, 0 or more.")]
    [Display(Name = "Grams used")]
    public decimal? UsedGrams { get; set; }
}

/// <summary>Discard one or more in-stock pieces with a reason.</summary>
public sealed class SampleDiscardPiecesViewModel : SamplePieceFormViewModel
{
    [MinLength(1, ErrorMessage = "Choose at least one piece to discard.")]
    [Display(Name = "Pieces in stock", Description = "Checked-out pieces must be returned first.")]
    public List<int> PieceNumbers { get; set; } = [];

    [Required(ErrorMessage = "Give a reason for discarding.")]
    [DataType(DataType.MultilineText)]
    [StringLength(500, ErrorMessage = "Shorten the reason to 500 characters or fewer.")]
    [Display(Name = "Reason", Description = "Up to 500 characters, for example contaminated or past expiry.")]
    public string? Reason { get; set; }

    [BindNever]
    [ValidateNever]
    public IReadOnlyList<SelectListItem> InStock { get; set; } = [];
}

/// <summary>
/// Move a shelved sample to another cell, with a reason (location rule 4; workflow action, FEATURE_STANDARD §3).
/// </summary>
public sealed class SampleMoveViewModel : SamplePieceFormViewModel, IShelfChoiceForm
{
    /// <summary>Where the sample is now, for example G1-1.</summary>
    [BindNever]
    [ValidateNever]
    public string CurrentLocation { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose the cell the sample moves to.")]
    [Display(Name = "Move to", Description = "Only cells with room are listed. The sample takes the place shown next to the cell.")]
    public string? ShelfLocation { get; set; }

    [Required(ErrorMessage = "Give a reason for the move.")]
    [DataType(DataType.MultilineText)]
    [StringLength(500, ErrorMessage = "Shorten the reason to 500 characters or fewer.")]
    [Display(Name = "Reason", Description = "Kept in the sample's location history.")]
    public string? Reason { get; set; }

    [BindNever]
    [ValidateNever]
    public IReadOnlyList<SelectListItem> ShelfOptions { get; set; } = [];

    [BindNever]
    [ValidateNever]
    public string? ShelfHint { get; set; }
}
