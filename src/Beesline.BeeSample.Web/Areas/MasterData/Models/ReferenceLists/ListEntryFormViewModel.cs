using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.MasterData.Application.ReferenceLists;

namespace Beesline.BeeSample.Web.Areas.MasterData.Models.ReferenceLists;

/// <summary>The Add and Rename form of a list entry.</summary>
public sealed class ListEntryFormViewModel
{
    /// <summary>Null when adding.</summary>
    public int? Id { get; set; }

    /// <summary>Concurrency token read when the form opened, base64.</summary>
    public string? RowVersion { get; set; }

    public ReferenceList List { get; set; } = ReferenceListNames.Default;

    [Required(ErrorMessage = "Enter a name.")]
    [StringLength(100, ErrorMessage = "Shorten the name to 100 characters or fewer.")]
    [Display(Name = "Name")]
    public string? Name { get; set; }
}
