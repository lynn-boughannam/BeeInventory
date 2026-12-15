namespace Beesline.BeeSample.MasterData.Domain;

/// <summary>What a raw material does in a formulation, for example Humectant or Emulsifier.</summary>
public sealed class Function : ListEntry
{
    public Function(string name)
        : base(name)
    {
    }
}
