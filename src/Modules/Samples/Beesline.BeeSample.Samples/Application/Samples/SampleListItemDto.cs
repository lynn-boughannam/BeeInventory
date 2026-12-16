using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// One row of the Sample Library. Weights are in grams, the raw-material unit of measure. Expiry is per piece:
/// <see cref="ExpiresOn"/> is the earliest of the pieces in stock or checked out, and <see cref="ExpiredPieces"/>
/// counts those already past it today.
/// </summary>
public sealed record SampleListItemDto(
    int Id,
    string Code,
    string RmName,
    SampleCategory Category,
    FragranceOrientation? Orientation,
    string Supplier,
    decimal RemainingGrams,
    DateOnly? ReceivedOn,
    DateOnly? ExpiresOn,
    bool IsDiscarded,
    int ExpiredPieces = 0);
