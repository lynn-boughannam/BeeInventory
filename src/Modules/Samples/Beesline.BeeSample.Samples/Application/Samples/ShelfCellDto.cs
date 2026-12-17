namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// A rack cell offered when a sample is shelved: G3, its used places out of 6, where the sample would go,
/// and the shelf-plan zone the cell belongs to (null when the cell is outside the plan).
/// </summary>
public sealed record ShelfCellDto(string Cell, int Used, int Capacity, string NextPlace, string? Zone);

/// <summary>
/// The cells that can still take a sample, and the one the shelf plan suggests for this sample. Zone is the
/// sample's zone with its range ("Organic", "F1–F2"); Suggested is null when that zone is full or there is none.
/// CurrentCell is the cell the sample is in now (G1 for G1-2), null before its first delivery.
/// </summary>
public sealed record ShelfChoicesDto(IReadOnlyList<ShelfCellDto> Cells, string? Suggested, string? Zone, string? ZoneRange, string? CurrentCell = null);
