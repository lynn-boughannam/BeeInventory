namespace Beesline.BeeSample.MasterData.Domain;

/// <summary>The physical state a sample arrives in, for example Powder, Liquid or Flakes.</summary>
public sealed class PhysicalForm : ListEntry
{
    public PhysicalForm(string name)
        : base(name)
    {
    }
}
