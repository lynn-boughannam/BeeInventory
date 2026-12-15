using System.ComponentModel.DataAnnotations;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>
/// The Receive delivery form, a workflow action on a sample (FEATURE_STANDARD §3). The serial number is assigned
/// on save; the shelf location is asked on the first delivery only.
/// </summary>
public sealed class SampleReceiveViewModel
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

    [RegularExpression("^[A-Ja-j][1-5](-[1-5])?$", ErrorMessage = "Enter a letter A–J and a level 1–5, with an optional sublevel 1–5: G3 or G3-2.")]
    [Display(Name = "Shelf location", Description = "A cell such as G3 gets the next free sublevel; G3-2 asks for that exact place.")]
    public string? ShelfLocation { get; set; }
}
