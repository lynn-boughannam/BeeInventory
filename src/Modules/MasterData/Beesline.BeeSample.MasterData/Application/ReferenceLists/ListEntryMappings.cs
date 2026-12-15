using Beesline.BeeSample.MasterData.Domain;

namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>Entity → DTO mappings.</summary>
internal static class ListEntryMappings
{
    public static ListEntryDetailsDto ToDetailsDto(this ListEntry entry, ReferenceList list)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new ListEntryDetailsDto(list, entry.Id, entry.Name, entry.IsActive, entry.RowVersion);
    }
}
