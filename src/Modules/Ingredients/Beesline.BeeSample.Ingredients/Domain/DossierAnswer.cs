using System.ComponentModel.DataAnnotations;

namespace Beesline.BeeSample.Ingredients.Domain;

/// <summary>
/// Endocrine disruptor and CMR answers. "Not available" is a real answer from a dossier, different from
/// not recorded (a null value). Ingredient rule 4.
/// </summary>
public enum DossierAnswer
{
    Yes = 1,
    No = 2,
    [Display(Name = "Not available")]
    NotAvailable = 3,
}
