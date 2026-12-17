using System.Globalization;
using Beesline.BeeSample.Samples.Application.Locations;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Locations;

/// <summary>DTO → view model, written out by hand (AI_GUIDELINES §7).</summary>
public static class LocationsViewModelMappings
{
    /// <param name="shelf">The drawer to open, for example "G1"; null or unknown shows the whole rack.</param>
    /// <param name="drawerUrl">The link of a drawer, from its cell.</param>
    public static LocationsIndexViewModel ToIndexViewModel(this RackDto rack, string? shelf, Func<string, string?> drawerUrl)
    {
        ArgumentNullException.ThrowIfNull(rack);
        ArgumentNullException.ThrowIfNull(drawerUrl);
        var opened = rack.Cells.FirstOrDefault(c => string.Equals(c.Cell, shelf?.Trim(), StringComparison.OrdinalIgnoreCase));
        return new LocationsIndexViewModel
        {
            Drawers = [.. rack.Cells.Select(c => new RackDrawer(
                c.Cell, c.Letter, c.Level, c.Colour, [.. c.Samples.Select(s => Dot(s.Stock))], Count(c), c.HasZeroStock, drawerUrl(c.Cell)))],
            Legend = [.. rack.Legend.Select(r => new LegendRow(
                r.Letter, [.. r.Entries.Select(e => new LegendEntry(e.Levels is null ? e.Name : $"{e.Name} ({e.Levels})", e.Colour))]))],
            Healthy = rack.Health.Available,
            ZeroStock = rack.Health.Zero,
            Discarded = rack.Health.Discarded,
            Shelf = opened is null ? null : ToShelf(opened),
        };
    }

    private static ShelfViewModel ToShelf(RackCellDto cell)
    {
        var rows = cell.Samples.Select(s => new ShelfSampleRow(
            s.Id,
            s.Code,
            s.RmName,
            s.Category,
            s.Place(),
            BeeFormat.Weight(s.RemainingGrams),
            s.Pieces,
            Dot(s.Stock),
            s.Stock switch { RackStock.Zero => "Zero stock", RackStock.Discarded => "Discarded", _ => "In stock" },
            s.Stock switch { RackStock.Zero => BadgeTone.Danger, RackStock.Discarded => BadgeTone.Neutral, _ => BadgeTone.Success })).ToList();
        return new ShelfViewModel
        {
            Title = cell.Zone is null ? $"Shelf {cell.Cell} (not in the plan)" : $"Shelf {cell.Cell} ({cell.Zone})",
            Colour = cell.Colour,
            Places = string.Create(CultureInfo.InvariantCulture, $"{cell.PlacesUsed} of {RackCellDto.Capacity} places used"),
            Samples = new PagedResult<ShelfSampleRow>(rows, rows.Count, 1, Math.Max(rows.Count, 1)),
        };
    }

    private static string Place(this RackSampleDto sample) => sample.Location;

    /// <summary>"Empty", "1 sample", "3 samples"; discarded ones are counted apart because they don't use a place.</summary>
    private static string Count(RackCellDto cell)
    {
        var active = cell.PlacesUsed;
        var discarded = cell.Samples.Count - active;
        if (cell.Samples.Count == 0)
        {
            return "Empty";
        }

        var text = active == 1 ? "1 sample" : string.Create(CultureInfo.InvariantCulture, $"{active} samples");
        return discarded == 0 ? text : string.Create(CultureInfo.InvariantCulture, $"{text} · {discarded} discarded");
    }

    private static HealthDot Dot(RackStock stock) => stock switch
    {
        RackStock.Zero => HealthDot.Zero,
        RackStock.Discarded => HealthDot.Discarded,
        _ => HealthDot.Healthy,
    };
}
