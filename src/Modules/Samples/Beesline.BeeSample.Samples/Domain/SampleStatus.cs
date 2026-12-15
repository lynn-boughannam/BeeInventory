using System.ComponentModel.DataAnnotations;

namespace Beesline.BeeSample.Samples.Domain;

/// <summary>A sample is discarded with a reason and can be restored; it keeps all its history (sample rule 4).</summary>
public enum SampleStatus
{
    [Display(Name = "Active")]
    Active = 1,

    [Display(Name = "Discarded")]
    Discarded = 2,
}
