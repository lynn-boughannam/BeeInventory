namespace Beesline.BeeSample.Samples.Application.Locations;

/// <summary>
/// The raw-material rack for the Locations &amp; Stock screen: every cell A1 to J5 with the samples in it, the
/// category legend of the shelf plan, and how many samples on the rack have stock.
/// </summary>
public sealed record RackDto(IReadOnlyList<RackCellDto> Cells, IReadOnlyList<ShelfLegendRowDto> Legend, StockHealthDto Health);

/// <summary>
/// One drawer of the rack. <see cref="Zone"/> and <see cref="Colour"/> are null when the cell is outside the
/// shelf plan. Samples are in place order (G1, G1-1, G1-2 …); discarded samples are listed but don't use a place.
/// </summary>
public sealed record RackCellDto(string Cell, char Letter, int Level, string? Zone, string? Colour, IReadOnlyList<RackSampleDto> Samples)
{
    public const int Capacity = 6;

    /// <summary>Places taken by active samples (location rule 3: discarded samples don't occupy a cell).</summary>
    public int PlacesUsed => Samples.Count(s => s.Stock != RackStock.Discarded);

    /// <summary>The drawer's tag turns red when any sample in it has zero stock.</summary>
    public bool HasZeroStock => Samples.Any(s => s.Stock == RackStock.Zero);
}

/// <summary>A sample in a drawer, with what is left of it across pieces in stock or checked out.</summary>
public sealed record RackSampleDto(
    int Id, string Code, string RmName, string Category, string Location, decimal RemainingGrams, int Pieces, RackStock Stock);

/// <summary>The stock dot: green has stock, red dashed zero, grey discarded. There is no low-stock level (stock rule 3).</summary>
public enum RackStock
{
    Available = 1,
    Zero = 2,
    Discarded = 3,
}

/// <summary>What one letter of the rack holds, for example F: Organic (1–2), Oils (3), not in the plan (4–5).</summary>
public sealed record ShelfLegendRowDto(char Letter, IReadOnlyList<ShelfLegendEntryDto> Entries);

/// <summary>
/// A zone on a letter. <see cref="Levels"/> is null when the zone takes the whole letter, otherwise "1–2" or "3".
/// <see cref="Colour"/> is null for the levels outside the plan.
/// </summary>
public sealed record ShelfLegendEntryDto(string Name, string? Colour, string? Levels);

/// <summary>Samples on the rack by stock dot.</summary>
public sealed record StockHealthDto(int Available, int Zero, int Discarded);
