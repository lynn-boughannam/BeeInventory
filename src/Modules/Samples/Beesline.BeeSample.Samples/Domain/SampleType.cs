namespace Beesline.BeeSample.Samples.Domain;

/// <summary>
/// What kind of material a sample is (requirements, decision 1). Every sample is a raw material today;
/// packaging is added later with its own fields.
/// </summary>
public enum SampleType
{
    RawMaterial = 1,
}
