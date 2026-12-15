using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.Samples.Domain;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>
/// The Add and Edit sample form. The code is assigned on save. Net weight is the only optional field; fragrance
/// orientation is required for Fragrance only (checked by the service).
/// </summary>
public sealed class SampleFormViewModel
{
    /// <summary>Null when adding.</summary>
    public int? Id { get; set; }

    /// <summary>Shown in the Edit page header.</summary>
    public string? Code { get; set; }

    /// <summary>Concurrency token read when the form opened, base64.</summary>
    public string? RowVersion { get; set; }

    [Required(ErrorMessage = "Enter the RM name.")]
    [StringLength(200, ErrorMessage = "Shorten the RM name to 200 characters or fewer.")]
    [Display(Name = "RM name")]
    public string? RmName { get; set; }

    [Required(ErrorMessage = "Choose a category.")]
    [Display(Name = "Category")]
    public SampleCategory? Category { get; set; }

    [Display(Name = "Fragrance orientation", Description = "Required for Fragrance samples only.")]
    public FragranceOrientation? Orientation { get; set; }

    [Required(ErrorMessage = "Choose the source.")]
    [Display(Name = "Source")]
    public SampleSource? Source { get; set; }

    [Required(ErrorMessage = "Choose a supplier.")]
    [Display(Name = "Supplier")]
    public int? SupplierId { get; set; }

    [Required(ErrorMessage = "Choose a function.")]
    [Display(Name = "Function")]
    public int? FunctionId { get; set; }

    [Required(ErrorMessage = "Choose a physical form.")]
    [Display(Name = "Physical form")]
    public int? PhysicalFormId { get; set; }

    [Required(ErrorMessage = "Choose a project.")]
    [Display(Name = "Project")]
    public int? ProjectId { get; set; }

    [Required(ErrorMessage = "Choose the hazard class.")]
    [Display(Name = "Hazard class")]
    public HazardClass? HazardClass { get; set; }

    [Required(ErrorMessage = "Say whether documents are available.")]
    [Display(Name = "Documents available")]
    public bool? DocumentsAvailable { get; set; }

    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Enter a net weight above 0.")]
    [Display(Name = "Net weight (g)")]
    public decimal? NetWeightGrams { get; set; }

    [MinLength(1, ErrorMessage = "Choose at least one INCI ingredient.")]
    [Display(Name = "INCI ingredients", Description = "Hold Ctrl to pick several.")]
    public List<int> IngredientIds { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Suppliers { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Functions { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<SelectListItem> PhysicalForms { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Projects { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<SelectListItem> Ingredients { get; set; } = [];

    public static IReadOnlyList<SelectListItem> YesNo => [new("Yes", "true"), new("No", "false")];
}
