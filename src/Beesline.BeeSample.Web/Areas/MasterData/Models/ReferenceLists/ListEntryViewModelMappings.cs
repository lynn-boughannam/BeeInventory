using Beesline.BeeSample.MasterData.Application.ReferenceLists;
using Beesline.BeeSample.SharedKernel.Paging;

namespace Beesline.BeeSample.Web.Areas.MasterData.Models.ReferenceLists;

/// <summary>DTO → view model and view model → command, written out by hand (AI_GUIDELINES §7).</summary>
public static class ListEntryViewModelMappings
{
    public static PagedResult<ListEntryRowViewModel> ToRows(this PagedResult<ListEntryListItemDto> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new PagedResult<ListEntryRowViewModel>(
            [.. result.Items.Select(i => new ListEntryRowViewModel(i.Id, i.Name, i.IsActive))],
            result.TotalCount,
            result.Page,
            result.PageSize);
    }

    public static ListEntryFormViewModel ToFormViewModel(this ListEntryDetailsDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new ListEntryFormViewModel
        {
            Id = dto.Id,
            RowVersion = Convert.ToBase64String(dto.RowVersion),
            List = dto.List,
            Name = dto.Name,
        };
    }

    public static CreateListEntryCommand ToCreateCommand(this ListEntryFormViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new CreateListEntryCommand(model.List, model.Name ?? string.Empty);
    }

    public static UpdateListEntryCommand ToUpdateCommand(this ListEntryFormViewModel model, int id)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new UpdateListEntryCommand(model.List, id, model.Name ?? string.Empty, DecodeRowVersion(model.RowVersion));
    }

    /// <summary>A tampered or missing token gives an empty one, which the service treats as "changed by someone else".</summary>
    private static byte[] DecodeRowVersion(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return [];
        }

        var buffer = new byte[value.Length];
        return Convert.TryFromBase64String(value, buffer, out var written) ? buffer[..written] : [];
    }
}
