namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>One row of the Sample Library, formatted for display.</summary>
public sealed record SampleRowViewModel(
    int Id,
    string Code,
    string RmName,
    string Category,
    string Supplier,
    string Remaining,
    bool IsZeroStock,
    string Received,
    string Expires,
    bool IsDiscarded,
    string? Expired = null);
