using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.SharedKernel.Auditing;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.TagHelpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Models.Dev;

// In-memory demo data for the UI Kit page (Development only). Nothing here touches a database.

public sealed record DemoSample(
    int Id,
    string Code,
    string Name,
    string Supplier,
    string Category,
    string Shelf,
    string ShelfColour,
    decimal? RemainingGrams,
    DateOnly? ExpiresOn,
    bool IsIncomplete,
    AuditInfo Audit)
{
    public string StatusText => IsIncomplete ? "Incomplete" : RemainingGrams == 0 ? "Zero stock" : "In stock";

    public BadgeTone StatusTone => IsIncomplete ? BadgeTone.Warning : RemainingGrams == 0 ? BadgeTone.Danger : BadgeTone.Success;
}

public sealed class DemoSampleForm
{
    [Required(ErrorMessage = "Enter a sample code, for example SL-0117.")]
    [StringLength(12, ErrorMessage = "Use at most 12 characters for the sample code.")]
    [Display(Name = "Sample code")]
    public string? Code { get; set; }

    [Required(ErrorMessage = "Choose a category.")]
    [Display(Name = "Category")]
    public string? Category { get; set; }

    [StringLength(40, ErrorMessage = "Use at most 40 characters for the serial number.")]
    [Display(Name = "Serial number", Description = "Tracks the batch of this delivery.")]
    public string? SerialNumber { get; set; }

    [Required(ErrorMessage = "Enter the expiry date.")]
    [Display(Name = "Expiry date")]
    public DateOnly? ExpiresOn { get; set; }

    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Enter a weight between 0 and 100,000 g.")]
    [Display(Name = "Weight received (g)")]
    public decimal? WeightGrams { get; set; }

    [Display(Name = "Hazardous material")]
    public bool IsHazardous { get; set; }

    [DataType(DataType.MultilineText)]
    [StringLength(500, ErrorMessage = "Use at most 500 characters for the notes.")]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }
}

public sealed class UiKitViewModel
{
    public required ListQuery Query { get; init; }

    public required PagedResult<DemoSample> Samples { get; init; }

    /// <summary>Category filter of the grid.</summary>
    public string? Category { get; init; }

    public required IReadOnlyList<SelectListItem> Categories { get; init; }

    public required DemoSampleForm Form { get; init; }

    public required DemoSample Featured { get; init; }
}

public static class DemoData
{
    private static readonly (string Shelf, string Colour)[] _shelves =
        [("H5-2", "#1caa52"), ("A2-1", "#ffe699"), ("H4-1", "#fee2d6"), ("I1", "#00b0f0"), ("C3-2", "#bdd7ee"), ("G1", "#66ccff")];

    private static readonly string[] _names =
    [
        "Orchid Veil Accord", "Basalt Mineral Blend", "Saffron Ember Accord", "Citrine Peel Oil",
        "Glacier Mint Oil", "Sunbleached Cotton Wax", "Amber Dune Resin", "Fig Leaf Absolute",
        "Sea Salt Extract", "Velvet Iris Butter", "Cedar Smoke Tincture", "Honeycomb Wax",
    ];

    private static readonly string[] _suppliers = ["Halcyon Aromatics", "Bluefen Chemicals", "Northwind Botanicals", "Marlowe & Sons"];

    public static IReadOnlyList<string> Categories { get; } = ["Fragrance", "Chemicals", "Natural", "Packaging"];

    public static IReadOnlyList<DemoSample> Samples { get; } = Build();

    public static DemoSample? Find(int id) => Samples.FirstOrDefault(s => s.Id == id);

    private static List<DemoSample> Build()
    {
        var created = new DateTime(2026, 3, 12, 9, 0, 0, DateTimeKind.Utc);
        var samples = new List<DemoSample>();
        for (var i = 0; i < 48; i++)
        {
            var number = 116 - i;
            var (shelf, colour) = _shelves[i % _shelves.Length];
            var incomplete = i % 11 == 5;
            decimal? remaining = incomplete ? null : i % 7 == 2 ? 0m : 25m + (i * 37 % 400) + (0.25m * (i % 4));

            samples.Add(new DemoSample(
                Id: number,
                Code: $"SL-{number:0000}",
                Name: _names[i % _names.Length],
                Supplier: _suppliers[i % _suppliers.Length],
                Category: Categories[i % Categories.Count],
                Shelf: shelf,
                ShelfColour: colour,
                RemainingGrams: remaining,
                ExpiresOn: incomplete ? null : new DateOnly(2027, 1, 31).AddMonths(i % 18),
                IsIncomplete: incomplete,
                Audit: new AuditInfo(
                    "Nadia Ferro",
                    created.AddDays(i),
                    i % 3 == 0 ? "Omar Selim" : null,
                    i % 3 == 0 ? created.AddDays(i + 200) : null)));
        }

        return samples;
    }
}
