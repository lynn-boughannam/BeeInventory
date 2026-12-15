namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// Receive a delivery of an existing sample as weighed pieces. The serial number is assigned on save.
/// <see cref="RowVersion"/> is the sample's value when the form opened (receiving rule 8).
/// </summary>
public sealed record ReceiveDeliveryCommand
{
    public required int SampleId { get; init; }

    public required byte[] RowVersion { get; init; }

    public required DateOnly ReceivedOn { get; init; }

    public required DateOnly ExpiresOn { get; init; }

    public required string Batch { get; init; }

    /// <summary>Grams, more than 0, to 0.01 g.</summary>
    public required decimal QuantityGrams { get; init; }

    public required int PieceCount { get; init; }

    /// <summary>One weight per piece, adding up to <see cref="QuantityGrams"/>. Empty splits the quantity equally.</summary>
    public IReadOnlyList<decimal> PieceWeights { get; init; } = [];

    /// <summary>A cell (G3) or an exact address (G3-2). Required on the first delivery only; later ones keep the place.</summary>
    public string? ShelfLocation { get; init; }
}
