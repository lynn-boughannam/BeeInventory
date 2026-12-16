namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// Hand an in-stock piece to a formulator without a request (checkout rule 4). The date can be backdated but
/// not in the future (rule 5). An expired piece needs a reason to be issued anyway (D5, recommended).
/// <see cref="RowVersion"/> is the sample's value when the form opened (receiving rule 8).
/// </summary>
public sealed record CheckOutPieceCommand
{
    public required int SampleId { get; init; }

    public required byte[] RowVersion { get; init; }

    public required int PieceNumber { get; init; }

    /// <summary>One of <see cref="ISampleService.GetFormulatorsAsync"/>. Only formulators hold pieces (D13, as today).</summary>
    public required string Formulator { get; init; }

    public required DateOnly CheckedOutOn { get; init; }

    /// <summary>Required when the piece is past its expiry date; kept in the history.</summary>
    public string? ExpiredReason { get; init; }
}

/// <summary>
/// Take a checked-out piece back and log how much was used: 0 up to its remaining quantity (checkout rules 6–7).
/// </summary>
public sealed record ReturnPieceCommand
{
    public required int SampleId { get; init; }

    public required byte[] RowVersion { get; init; }

    public required int PieceNumber { get; init; }

    public required DateOnly ReturnedOn { get; init; }

    /// <summary>Grams used while the piece was out, to 0.01 g. 0 means it came back untouched.</summary>
    public required decimal UsedGrams { get; init; }
}

/// <summary>Discard one or more in-stock pieces with a reason (checkout rule 10).</summary>
public sealed record DiscardPiecesCommand
{
    public required int SampleId { get; init; }

    public required byte[] RowVersion { get; init; }

    public required IReadOnlyList<int> PieceNumbers { get; init; }

    public required string Reason { get; init; }
}
