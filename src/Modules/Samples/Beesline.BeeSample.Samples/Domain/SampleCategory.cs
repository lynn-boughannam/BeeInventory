using System.ComponentModel.DataAnnotations;

namespace Beesline.BeeSample.Samples.Domain;

/// <summary>Category of a raw-material sample. It also decides the default shelf zone (shelf plan).</summary>
public enum SampleCategory
{
    Chemicals = 1,
    Wax = 2,
    Colorant = 3,
    Extract = 4,
    Oils = 5,
    Herbs = 6,

    [Display(Name = "Essential Oils")]
    EssentialOils = 7,

    Fragrance = 8,
}
