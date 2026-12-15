namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>Rename an entry. <see cref="RowVersion"/> is the value read when the form opened.</summary>
public sealed record UpdateListEntryCommand(ReferenceList List, int Id, string Name, byte[] RowVersion);
