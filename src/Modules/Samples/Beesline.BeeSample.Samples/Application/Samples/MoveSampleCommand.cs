namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// Move a shelved sample to another cell, with a reason (location rule 4). The sample takes the cell's next free
/// place, or the chosen sublevel if it is free (rule 2). <see cref="RowVersion"/> is the sample's value when the
/// form opened.
/// </summary>
public sealed record MoveSampleCommand
{
    public required int SampleId { get; init; }

    public required byte[] RowVersion { get; init; }

    /// <summary>A cell such as G2, or a place such as G2-3.</summary>
    public required string ShelfLocation { get; init; }

    /// <summary>1–500 characters; kept in the location history.</summary>
    public required string Reason { get; init; }
}
