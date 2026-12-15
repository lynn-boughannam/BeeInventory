namespace Beesline.BeeSample.MasterData.Domain;

/// <summary>A grouping used on ingredient records, for example Esters or Fatty alcohols.</summary>
public sealed class ChemicalFamily : ListEntry
{
    public ChemicalFamily(string name)
        : base(name)
    {
    }
}
