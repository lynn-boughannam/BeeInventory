namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>One row of a reference list.</summary>
public sealed record ListEntryListItemDto(int Id, string Name, bool IsActive);
