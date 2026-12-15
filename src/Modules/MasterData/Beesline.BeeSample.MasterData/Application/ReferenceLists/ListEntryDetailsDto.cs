namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>An entry, for the Rename form.</summary>
public sealed record ListEntryDetailsDto(ReferenceList List, int Id, string Name, bool IsActive, byte[] RowVersion);
