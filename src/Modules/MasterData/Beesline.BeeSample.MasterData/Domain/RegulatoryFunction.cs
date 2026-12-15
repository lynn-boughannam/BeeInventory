namespace Beesline.BeeSample.MasterData.Domain;

/// <summary>What an ingredient does by regulation, for example Emollient or Preservative.</summary>
public sealed class RegulatoryFunction : ListEntry
{
    public RegulatoryFunction(string name)
        : base(name)
    {
    }
}
