namespace Beesline.BeeSample.Samples.Domain;

/// <summary>
/// A zone of the shelf plan: the cells reserved for a source (Natural, Organic), a category, or a fragrance
/// orientation. Some zones are a band of letters or levels. <see cref="Colour"/> tints the zone's cells on the rack
/// (shelf colours are data, LOOK_AND_FEEL §2).
/// </summary>
public sealed record ShelfZone(
    string Name,
    IReadOnlyList<ShelfAddress> Cells,
    SampleSource? Source = null,
    SampleCategory? Category = null,
    FragranceOrientation? Orientation = null,
    string? Colour = null)
{
    /// <summary>The cells from letter <paramref name="firstLetter"/> to <paramref name="lastLetter"/>, levels <paramref name="firstLevel"/> to <paramref name="lastLevel"/>.</summary>
    public static IReadOnlyList<ShelfAddress> Band(char firstLetter, char lastLetter, int firstLevel, int lastLevel) =>
        [.. Enumerable.Range(firstLetter, lastLetter - firstLetter + 1).SelectMany(letter =>
            Enumerable.Range(firstLevel, lastLevel - firstLevel + 1).Select(level => new ShelfAddress((char)letter, level, null)))];

    /// <summary>The zone's cells written as a range, for example F1–F2 or C1–E5.</summary>
    public string Range => Cells.Count == 1 ? Cells[0].ToString() : $"{Cells[0]}–{Cells[^1]}";
}

/// <summary>
/// Decides the default zone of a raw-material sample (location rules): source first (Natural and Organic have
/// their own zones whatever the category), then category, and for Fragrance the orientation. The most specific
/// rule wins. The suggestion can always be overridden.
/// </summary>
public sealed class ShelfPlan(IReadOnlyList<ShelfZone> zones)
{
    public IReadOnlyList<ShelfZone> Zones { get; } = zones;

    public ShelfZone? ZoneFor(SampleSource source, SampleCategory category, FragranceOrientation? orientation) =>
        Zones.FirstOrDefault(z => z.Source == source && z.Category is null)
        ?? Zones.FirstOrDefault(z => z.Source is null && z.Category == category && orientation is not null && z.Orientation == orientation)
        ?? Zones.FirstOrDefault(z => z.Source is null && z.Category == category && z.Orientation is null);

    /// <summary>The zone a cell belongs to, or null when the cell is outside the plan.</summary>
    public ShelfZone? ZoneOf(ShelfAddress address) => Zones.FirstOrDefault(z => z.Cells.Contains(address.Cell));

    /// <summary>The first cell of the zone that can still take a sample, or null when the zone is full.</summary>
    public static ShelfAddress? Suggest(ShelfZone zone, IEnumerable<ShelfAddress> occupied)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var used = occupied.ToList();
        return zone.Cells.Where(c => c.PlaceAmong(used) is not null).Select(c => (ShelfAddress?)c).FirstOrDefault();
    }
}
