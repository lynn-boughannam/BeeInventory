using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.SharedKernel.Auditing;

namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// The full sample, for the Details page and the Edit form. Stock, transactions and locations are read-only
/// here; receiving, checkouts and moves get their own screens.
/// </summary>
public sealed record SampleDetailsDto
{
    public required int Id { get; init; }

    public required string Code { get; init; }

    public required string RmName { get; init; }

    public SampleType Type { get; init; } = SampleType.RawMaterial;

    /// <summary>Raw materials are held in grams.</summary>
    public string UnitOfMeasure { get; init; } = "g";

    public required SampleStatus Status { get; init; }

    public required SampleCategory Category { get; init; }

    public FragranceOrientation? Orientation { get; init; }

    public required SampleSource Source { get; init; }

    public required LookupItemDto Supplier { get; init; }

    public required LookupItemDto Function { get; init; }

    public required LookupItemDto PhysicalForm { get; init; }

    public required LookupItemDto Project { get; init; }

    public required HazardClass HazardClass { get; init; }

    public required bool DocumentsAvailable { get; init; }

    public decimal? NetWeightGrams { get; init; }

    /// <summary>Where the sample is now, for example H5-2.</summary>
    public string? ShelfLocation { get; init; }

    public IReadOnlyList<SampleIngredientDto> Ingredients { get; init; } = [];

    public IReadOnlyList<SamplePieceDto> Pieces { get; init; } = [];

    /// <summary>Newest first.</summary>
    public IReadOnlyList<SampleTransactionDto> Transactions { get; init; } = [];

    /// <summary>Newest first.</summary>
    public IReadOnlyList<SampleLocationDto> Locations { get; init; } = [];

    public SampleDiscardDto? Discard { get; init; }

    public required AuditInfo Audit { get; init; }

    /// <summary>Concurrency token: an update must send back the value it read.</summary>
    public required byte[] RowVersion { get; init; }

    /// <summary>Grams left across pieces still in stock or checked out.</summary>
    public decimal RemainingGrams => Pieces.Where(p => p.State is PieceState.InStock or PieceState.CheckedOut).Sum(p => p.RemainingGrams);

    /// <summary>Something has happened to the sample, so it can't be deleted permanently (sample rule 7).</summary>
    public bool HasHistory => Transactions.Count > 0;

    /// <summary>Kept when more is received; the latest delivery is shown separately (D3, proposed).</summary>
    public DateOnly? FirstReceivedOn => Pieces.Count == 0 ? null : Pieces.Min(p => p.ReceivedOn);

    /// <summary>Pieces in stock or checked out that are past their expiry on <paramref name="today"/>.</summary>
    public int ExpiredPieces(DateOnly today) =>
        Pieces.Count(p => p.State is PieceState.InStock or PieceState.CheckedOut && p.ExpiresOn < today);

    public DateOnly? LastReceivedOn => Pieces.Count == 0 ? null : Pieces.Max(p => p.ReceivedOn);

    /// <summary>The earliest expiry of the pieces still in stock or checked out. Each delivery has its own expiry.</summary>
    public DateOnly? ExpiresOn => Pieces.Where(p => p.State is PieceState.InStock or PieceState.CheckedOut)
        .Select(p => (DateOnly?)p.ExpiresOn).Min();
}

/// <summary>An ingredient of the sample's INCI composition.</summary>
public sealed record SampleIngredientDto(int IngredientId, string Code, string InciName);

/// <summary>
/// One container of the sample, from one delivery (serial number and batch). <see cref="HeldBy"/> and
/// <see cref="HeldSince"/> are set while the piece is checked out.
/// </summary>
public sealed record SamplePieceDto(
    int Number,
    string SerialNumber,
    string Batch,
    DateOnly ReceivedOn,
    DateOnly ExpiresOn,
    decimal ReceivedGrams,
    decimal RemainingGrams,
    PieceState State,
    string? HeldBy,
    DateOnly? HeldSince = null);

/// <summary>Where a piece is in its life.</summary>
public enum PieceState
{
    InStock = 1,
    CheckedOut = 2,
    Depleted = 3,
    Discarded = 4,
}

/// <summary>Something that happened to the sample's stock.</summary>
public sealed record SampleTransactionDto(DateOnly On, string Kind, decimal? Grams, string Description, string LoggedBy);

/// <summary>A place the sample has been kept.</summary>
public sealed record SampleLocationDto(DateOnly Since, string Location, string MovedBy, string? Note);

/// <summary>Why and when a discarded sample was discarded.</summary>
public sealed record SampleDiscardDto(string Reason, string By, DateTime AtUtc);
