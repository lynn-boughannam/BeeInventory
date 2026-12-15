using System.ComponentModel.DataAnnotations;

namespace Beesline.BeeSample.Samples.Domain;

/// <summary>Hazard class of a raw-material sample.</summary>
public enum HazardClass
{
    Hazardous = 1,

    [Display(Name = "Non-hazardous")]
    NonHazardous = 2,
}
