using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.SharedKernel.Results;

namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>The only entry point the Reference Lists controller uses (FEATURE_STANDARD §2).</summary>
public interface IListEntryService
{
    Task<PagedResult<ListEntryListItemDto>> ListAsync(ListEntryListQuery query, CancellationToken ct);

    /// <summary>Fails with NotFound when the list has no entry with this ID.</summary>
    Task<Result<ListEntryDetailsDto>> GetAsync(ReferenceList list, int id, CancellationToken ct);

    /// <summary>Returns the new entry's ID. Fails on a name already in the list (ignoring case and spacing).</summary>
    Task<Result<int>> CreateAsync(CreateListEntryCommand command, CancellationToken ct);

    /// <summary>Renames the entry everywhere it's used. Fails on a duplicate name, or when someone else saved it first.</summary>
    Task<Result> UpdateAsync(UpdateListEntryCommand command, CancellationToken ct);

    /// <summary>The entry stays on the records that use it, but can't be picked for new ones.</summary>
    Task<Result> DeactivateAsync(ReferenceList list, int id, CancellationToken ct);

    Task<Result> ReactivateAsync(ReferenceList list, int id, CancellationToken ct);
}
