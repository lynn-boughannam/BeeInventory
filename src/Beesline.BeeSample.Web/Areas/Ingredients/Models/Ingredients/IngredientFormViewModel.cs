using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.Ingredients.Domain;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Ingredients.Models.Ingredients;

/// <summary>The Add and Edit ingredient form. Only the INCI name is required (ingredient rule 1).</summary>
public sealed class IngredientFormViewModel
{
    /// <summary>Null when adding.</summary>
    public int? Id { get; set; }

    /// <summary>Concurrency token read when the form opened, base64.</summary>
    public string? RowVersion { get; set; }

    [Required(ErrorMessage = "Enter the INCI name.")]
    [StringLength(200, ErrorMessage = "Shorten the INCI name to 200 characters or fewer.")]
    [Display(Name = "INCI name")]
    public string? InciName { get; set; }

    [Display(Name = "Chemical family")]
    public int? ChemicalFamilyId { get; set; }

    [Display(Name = "Regulatory function")]
    public int? RegulatoryFunctionId { get; set; }

    [StringLength(100, ErrorMessage = "Shorten the molecular formula to 100 characters or fewer.")]
    [Display(Name = "Molecular formula")]
    public string? MolecularFormula { get; set; }

    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Enter a molecular weight above 0.")]
    [Display(Name = "Molecular weight (g/mol)")]
    public decimal? MolecularWeight { get; set; }

    [DataType(DataType.MultilineText)]
    [RegularExpression(@"^[\d\s,\-]*$", ErrorMessage = "Enter CAS numbers as digits and hyphens, for example 7732-18-5.")]
    [Display(Name = "CAS numbers", Description = "One per line, for example 7732-18-5. Duplicates are ignored.")]
    public string? CasNumbers { get; set; }

    [Display(Name = "EU regulation")]
    public YesNoAnswer? EuRegulation { get; set; }

    [StringLength(100, ErrorMessage = "Shorten the EU annex to 100 characters or fewer.")]
    [Display(Name = "EU annex")]
    public string? EuAnnex { get; set; }

    [StringLength(500, ErrorMessage = "Shorten the restriction to 500 characters or fewer.")]
    [Display(Name = "Restriction")]
    public string? Restriction { get; set; }

    [StringLength(500, ErrorMessage = "Shorten the EU opinion to 500 characters or fewer.")]
    [Display(Name = "EU opinion")]
    public string? EuOpinion { get; set; }

    [Display(Name = "China listed")]
    public YesNoAnswer? ChinaListed { get; set; }

    [Display(Name = "Endocrine disruptor")]
    public DossierAnswer? EndocrineDisruptor { get; set; }

    [Display(Name = "CMR")]
    public DossierAnswer? Cmr { get; set; }

    [StringLength(100, ErrorMessage = "Shorten the dermal absorption to 100 characters or fewer.")]
    [Display(Name = "Dermal absorption (DAP)")]
    public string? DermalAbsorption { get; set; }

    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Enter a NOAEL of 0 or more.")]
    [Display(Name = "NOAEL (mg/kg bw/day)")]
    public decimal? Noael { get; set; }

    [Display(Name = "Biodegradability")]
    public Biodegradability? Biodegradability { get; set; }

    [Display(Name = "PBT")]
    public YesNoAnswer? Pbt { get; set; }

    [Display(Name = "Aquatic toxicity")]
    public YesNoAnswer? AquaticToxicity { get; set; }

    [StringLength(200, ErrorMessage = "Shorten the hazard statements to 200 characters or fewer.")]
    [Display(Name = "Aquatic hazard statements", Description = "For example H411.")]
    public string? HazardStatements { get; set; }

    [Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5.")]
    [Display(Name = "YUKA rating")]
    public int? YukaRating { get; set; }

    [Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5.")]
    [Display(Name = "INCI Beauty rating")]
    public int? InciBeautyRating { get; set; }

    [Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5.")]
    [Display(Name = "Beesline rating")]
    public int? BeeslineRating { get; set; }

    [StringLength(2000, ErrorMessage = "Shorten the comments to 2,000 characters or fewer.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Comments")]
    public string? Comments { get; set; }

    [ValidateNever]
    public IReadOnlyList<SelectListItem> ChemicalFamilies { get; set; } = [];

    [ValidateNever]
    public IReadOnlyList<SelectListItem> RegulatoryFunctions { get; set; } = [];

    /// <summary>Rating options, best first.</summary>
    public static IReadOnlyList<SelectListItem> Ratings =>
        [.. Enumerable.Range(1, 5).Reverse().Select(r => new SelectListItem($"{r} / 5", r.ToString(System.Globalization.CultureInfo.InvariantCulture)))];
}
