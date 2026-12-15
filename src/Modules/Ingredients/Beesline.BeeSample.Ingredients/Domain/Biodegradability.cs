using System.ComponentModel.DataAnnotations;

namespace Beesline.BeeSample.Ingredients.Domain;

/// <summary>Biodegradability of an ingredient. A null value means it has not been recorded.</summary>
public enum Biodegradability
{
    [Display(Name = "Not biodegradable")]
    NotBiodegradable = 1,
    [Display(Name = "Readily biodegradable")]
    ReadilyBiodegradable = 2,
    [Display(Name = "Not applicable")]
    NotApplicable = 3,
}
