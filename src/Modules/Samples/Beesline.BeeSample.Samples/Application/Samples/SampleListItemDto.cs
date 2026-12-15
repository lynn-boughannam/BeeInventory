using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>One row of the Sample Library. Weights are in grams, the raw-material unit of measure.</summary>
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
    bool IsDiscarded);
