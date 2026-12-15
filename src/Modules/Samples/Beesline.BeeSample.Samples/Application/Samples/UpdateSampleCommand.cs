namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>Save changes to a sample. <see cref="RowVersion"/> is the value read when the form opened.</summary>
public sealed record UpdateSampleCommand : SampleFields
{
    public required int Id { get; init; }

    public required byte[] RowVersion { get; init; }
}
