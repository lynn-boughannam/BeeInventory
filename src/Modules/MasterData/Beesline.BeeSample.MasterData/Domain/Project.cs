namespace Beesline.BeeSample.MasterData.Domain;

/// <summary>A project a sample is assigned to. Sample creation requires one.</summary>
public sealed class Project : ListEntry
{
    public Project(string name)
        : base(name)
    {
    }
}
