namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>A rack cell offered when a sample is shelved: G3, its used places out of 6, and where the sample would go.</summary>
public sealed record ShelfCellDto(string Cell, int Used, int Capacity, string NextPlace);
