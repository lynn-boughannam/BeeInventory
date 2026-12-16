using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>A form that asks where a sample goes on the rack: Receive (first delivery) and Move.</summary>
public interface IShelfChoiceForm
{
    string? ShelfLocation { get; set; }

    IReadOnlyList<SelectListItem> ShelfOptions { get; set; }

    string? ShelfHint { get; set; }
}
