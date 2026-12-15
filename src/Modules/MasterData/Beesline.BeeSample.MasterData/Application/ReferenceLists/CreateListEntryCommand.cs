namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>Add an entry to a reference list.</summary>
public sealed record CreateListEntryCommand(ReferenceList List, string Name);
