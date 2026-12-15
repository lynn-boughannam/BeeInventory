namespace Beesline.BeeSample.MasterData.Domain;

/// <summary>A company samples are sourced from, picked on samples and sample orders.</summary>
public sealed class Supplier : ListEntry
{
    public Supplier(string name)
        : base(name)
    {
    }
}
