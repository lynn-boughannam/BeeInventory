using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>
/// The Receive delivery form, a workflow action on a sample (FEATURE_STANDARD §3). The serial number is assigned
/// on save; the shelf location is asked on the first delivery only.
/// </summary>
public sealed class SampleReceiveViewModel : IShelfChoiceForm
{
    public int Id { get; set; }

    /// <summary>Shown in the page header; posted back so the form can be shown again.</summary>
    public string? Code { get; set; }

    public string? RmName { get; set; }

    /// <summary>The sample has never been received, so it has no place on the rack yet.</summary>
    public bool NeedsShelfLocation { get; set; }

    /// <summary>The sample's concurrency token when the form opened, base64.</summary>
    public string? RowVersion { get; set; }

    [Required(ErrorMessage = "Enter the reception date.")]
    [Display(Name = "Reception date")]
    public DateOnly? ReceivedOn { get; set; }

    [Required(ErrorMessage = "Enter the expiry date.")]
    [Display(Name = "Expiry date")]
    public DateOnly? ExpiresOn { get; set; }

    [Required(ErrorMessage = "Enter the batch or lot.")]
    [StringLength(50, ErrorMessage = "Shorten the batch to 50 characters or fewer.")]
    [Display(Name = "Batch / lot")]
    public string? Batch { get; set; }

    [Required(ErrorMessage = "Enter the quantity received.")]
    [Range(typeof(decimal), "0.01", "100000000", ErrorMessage = "Enter a quantity above 0 g.")]
    [Display(Name = "Quantity received (g)")]
    public decimal? QuantityGrams { get; set; }

    [Required(ErrorMessage = "Enter the number of pieces.")]
    [Range(1, 500, ErrorMessage = "Enter 1 to 500 pieces.")]
    [Display(Name = "Number of pieces")]
    public int? PieceCount { get; set; }

    [DataType(DataType.MultilineText)]
    [RegularExpression(@"^[\d\s.;]*$", ErrorMessage = "Enter weights in grams with a dot for decimals, one per line, for example 25.50.")]
    [Display(Name = "Piece weights (g)", Description = "Optional. One weight per line, adding up to the quantity received. Leave empty to split it into equal pieces.")]
    public string? PieceWeights { get; set; }

    [Display(Name = "Shelf location", Description = "Only cells with room are listed. The sample takes the place shown next to the cell.")]
    public string? ShelfLocation { get; set; }

    /// <summary>The rack cells that can still take a sample, grouped by letter. Filled by the controller, never posted.</summary>
    [BindNever]
    [ValidateNever]
    public IReadOnlyList<SelectListItem> ShelfOptions { get; set; } = [];

    /// <summary>Where the shelf plan puts this sample, or why it has no suggestion. Never posted.</summary>
    [BindNever]
    [ValidateNever]
    public string? ShelfHint { get; set; }
}
