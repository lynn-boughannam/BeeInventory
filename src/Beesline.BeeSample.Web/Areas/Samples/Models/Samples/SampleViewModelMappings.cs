using System.Globalization;
using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.TagHelpers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>DTO → view model and view model → command, written out by hand (AI_GUIDELINES §7).</summary>
public static class SampleViewModelMappings
{
    private static readonly char[] _weightSeparators = ['\r', '\n', ' ', '\t', ';'];

    public static PagedResult<SampleRowViewModel> ToRows(this PagedResult<SampleListItemDto> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new PagedResult<SampleRowViewModel>([.. result.Items.Select(ToRow)], result.TotalCount, result.Page, result.PageSize);
    }

    public static SampleRowViewModel ToRow(this SampleListItemDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new SampleRowViewModel(
            dto.Id,
            dto.Code,
            dto.RmName,
            CategoryText(dto.Category, dto.Orientation),
            dto.Supplier,
            BeeFormat.Weight(dto.RemainingGrams),
            dto.RemainingGrams == 0,
            BeeFormat.Date(dto.ReceivedOn),
            BeeFormat.Date(dto.ExpiresOn),
            dto.IsDiscarded,
            ExpiredText(dto.ExpiredPieces));
    }

    /// <summary>"1 piece expired", "3 pieces expired", or null when none has.</summary>
    public static string? ExpiredText(int count) => count switch
    {
        0 => null,
        1 => "1 piece expired",
        _ => string.Create(CultureInfo.InvariantCulture, $"{count} pieces expired"),
    };

    /// <summary>
    /// <paramref name="pending"/> are the pieces someone has asked for; <paramref name="canRequest"/> is true for a
    /// formulator, who gets a Request button on each in-stock piece nobody has asked for yet.
    /// </summary>
    public static SampleDetailsViewModel ToDetailsViewModel(
        this SampleDetailsDto dto, bool canManage, DateOnly today, IReadOnlyList<PendingRequestDto>? pending = null, bool canRequest = false)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var requested = (pending ?? []).ToDictionary(r => r.PieceNumber, r => r.RequestedBy);
        var active = dto.Status == SampleStatus.Active;
        var live = dto.Pieces.Count(p => p.State is PieceState.InStock or PieceState.CheckedOut);
        return new SampleDetailsViewModel
        {
            Id = dto.Id,
            Code = dto.Code,
            RmName = dto.RmName,
            IsDiscarded = dto.Status == SampleStatus.Discarded,
            DiscardNote = dto.Discard is { } d
                ? $"Discarded on {BeeFormat.DateFromUtc(d.AtUtc)} by {d.By}: {d.Reason}"
                : null,
            Type = "Raw material",
            Category = BeeFormat.Display(dto.Category)!,
            Orientation = BeeFormat.Display(dto.Orientation),
            Source = BeeFormat.Display(dto.Source)!,
            Supplier = dto.Supplier.Name,
            Function = dto.Function.Name,
            PhysicalForm = dto.PhysicalForm.Name,
            Project = dto.Project.Name,
            HazardClass = BeeFormat.Display(dto.HazardClass)!,
            DocumentsAvailable = dto.DocumentsAvailable ? "Yes" : "No",
            NetWeight = dto.NetWeightGrams is null ? null : $"{BeeFormat.Weight(dto.NetWeightGrams)} {dto.UnitOfMeasure}",
            ShelfLocation = dto.ShelfLocation,
            Received = BeeFormat.Date(dto.FirstReceivedOn),
            LastReceived = BeeFormat.Date(dto.LastReceivedOn),
            Expires = BeeFormat.Date(dto.ExpiresOn),
            Expired = ExpiredText(dto.ExpiredPieces(today)),
            StockSummary = dto.Pieces.Count == 0
                ? "Nothing received yet. Deliveries are recorded when stock arrives."
                : $"Received in total: {BeeFormat.Weight(dto.Pieces.Sum(p => p.ReceivedGrams))} {dto.UnitOfMeasure} in {Pieces(dto.Pieces.Count)}. "
                    + $"Remaining: {BeeFormat.Weight(dto.RemainingGrams)} {dto.UnitOfMeasure} across {Pieces(live)} in stock or checked out.",
            Ingredients = [.. dto.Ingredients.Select(i => new SampleIngredientRow(i.IngredientId, i.Code, i.InciName))],
            Pieces = OnePage(dto.Pieces.Select(p => ToPieceRow(
                p, canManage && active, today, requested.GetValueOrDefault(p.Number), canRequest && active, canManage))),
            Transactions = OnePage(dto.Transactions.Select(t => new SampleTransactionRow(
                BeeFormat.Date(t.On), t.Kind, BeeFormat.Weight(t.Grams), t.Description, t.LoggedBy))),
            Locations = OnePage(dto.Locations.Select(l => new SampleLocationRow(
                BeeFormat.Date(l.Since), l.Location, l.MovedBy, l.Note ?? BeeFormat.Missing))),
            Audit = dto.Audit,
            CanManage = canManage,
            CanDelete = canManage && !dto.HasHistory,
            CanReceive = canManage && dto.Status == SampleStatus.Active,
            CanDiscardPieces = canManage && dto.Status == SampleStatus.Active && dto.Pieces.Any(p => p.State == PieceState.InStock),
        };
    }

    public static SampleFormViewModel ToFormViewModel(this SampleDetailsDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new SampleFormViewModel
        {
            Id = dto.Id,
            Code = dto.Code,
            RowVersion = Convert.ToBase64String(dto.RowVersion),
            RmName = dto.RmName,
            Category = dto.Category,
            Orientation = dto.Orientation,
            Source = dto.Source,
            SupplierId = dto.Supplier.Id,
            FunctionId = dto.Function.Id,
            PhysicalFormId = dto.PhysicalForm.Id,
            ProjectId = dto.Project.Id,
            HazardClass = dto.HazardClass,
            DocumentsAvailable = dto.DocumentsAvailable,
            NetWeightGrams = dto.NetWeightGrams,
            IngredientIds = [.. dto.Ingredients.Select(i => i.IngredientId)],
        };
    }

    private static string Pieces(int count) => count == 1 ? "1 piece" : string.Create(CultureInfo.InvariantCulture, $"{count} pieces");

    public static SampleReceiveViewModel ToReceiveViewModel(this SampleDetailsDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new SampleReceiveViewModel
        {
            Id = dto.Id,
            Code = dto.Code,
            RmName = dto.RmName,
            NeedsShelfLocation = dto.ShelfLocation is null,
            RowVersion = Convert.ToBase64String(dto.RowVersion),
        };
    }

    /// <summary>Only called with a valid model. Piece weights are split on lines, spaces and semicolons.</summary>
    public static ReceiveDeliveryCommand ToReceiveCommand(this SampleReceiveViewModel model, int id)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new ReceiveDeliveryCommand
        {
            SampleId = id,
            RowVersion = DecodeRowVersion(model.RowVersion),
            ReceivedOn = model.ReceivedOn.GetValueOrDefault(),
            ExpiresOn = model.ExpiresOn.GetValueOrDefault(),
            Batch = model.Batch ?? string.Empty,
            QuantityGrams = model.QuantityGrams.GetValueOrDefault(),
            PieceCount = model.PieceCount.GetValueOrDefault(),
            PieceWeights = SplitWeights(model.PieceWeights),
            ShelfLocation = model.NeedsShelfLocation ? model.ShelfLocation : null,
        };
    }

    /// <summary>
    /// One option per rack cell with room, grouped by letter with the zones it holds: "F1 · Organic · empty" or
    /// "G3 · Wax · 2 of 6 used, goes in G3-2". The value is the cell; the service puts the sample in that cell's
    /// next free place. With <paramref name="preselect"/>, the shelf plan's suggestion is chosen; it stays editable.
    /// </summary>
    /// <summary>
    /// Fills the shelf list and hint. With <paramref name="moving"/>, the sample's current cell is left out of the
    /// list (a move goes to another cell) and never suggested; when the shelf plan's suggestion is that cell, the
    /// hint says the sample is already in its zone.
    /// </summary>
    public static T WithShelfChoices<T>(this T model, ShelfChoicesDto choices, bool preselect, bool moving = false)
        where T : IShelfChoiceForm
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(choices);
        var currentCell = moving ? choices.CurrentCell : null;
        var cells = choices.Cells.Where(c => c.Cell != currentCell).ToList();
        var inPlace = currentCell is not null && choices.Suggested == currentCell;
        var suggested = inPlace ? null : choices.Suggested;
        if (preselect && suggested is not null)
        {
            model.ShelfLocation = suggested;
        }

        var groups = cells
            .GroupBy(c => c.Cell[0])
            .ToDictionary(g => g.Key, g => new SelectListGroup { Name = GroupName(g.Key, g) });
        model.ShelfOptions = [.. cells.Select(c => new SelectListItem(OptionText(c, c.Cell == suggested), c.Cell)
        {
            Group = groups[c.Cell[0]],
        })];
        model.ShelfHint = (choices.Zone, suggested) switch
        {
            (null, _) => "The shelf plan has no zone for this sample. Choose a cell.",
            (_, null) when inPlace => $"It is already in its {choices.Zone} zone ({choices.ZoneRange}). Choose any other cell.",
            (_, null) => $"The {choices.Zone} zone ({choices.ZoneRange}) is full. Choose another cell.",
            _ => $"Suggested by the shelf plan: {choices.Zone} zone ({choices.ZoneRange}). Choose another cell if the sample goes elsewhere.",
        };
        return model;
    }

    private static string GroupName(char letter, IEnumerable<ShelfCellDto> cells)
    {
        var zones = cells.Select(c => c.Zone).OfType<string>().Distinct().ToList();
        return zones.Count == 0 ? $"Letter {letter}" : $"Letter {letter} — {string.Join(", ", zones)}";
    }

    private static string OptionText(ShelfCellDto cell, bool suggested)
    {
        var room = cell.Used == 0
            ? "empty"
            : string.Create(CultureInfo.InvariantCulture, $"{cell.Used} of {cell.Capacity} used, goes in {cell.NextPlace}");
        var zone = cell.Zone is null ? "not in the plan" : cell.Zone;
        return $"{cell.Cell} · {zone} · {room}{(suggested ? " (suggested)" : string.Empty)}";
    }

    /// <summary>Fills the pick lists, which are not posted back with the form.</summary>
    public static SampleFormViewModel WithLookups(this SampleFormViewModel model, SampleLookupsDto lookups)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(lookups);
        model.Suppliers = ToOptions(lookups.Suppliers);
        model.Functions = ToOptions(lookups.Functions);
        model.PhysicalForms = ToOptions(lookups.PhysicalForms);
        model.Projects = ToOptions(lookups.Projects);
        model.Ingredients = ToOptions(lookups.Ingredients);
        return model;
    }

    /// <summary>Only called with a valid model, so the required values are present.</summary>
    public static CreateSampleCommand ToCreateCommand(this SampleFormViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new CreateSampleCommand
        {
            RmName = model.RmName ?? string.Empty,
            Category = model.Category.GetValueOrDefault(),
            Orientation = model.Orientation,
            Source = model.Source.GetValueOrDefault(),
            SupplierId = model.SupplierId.GetValueOrDefault(),
            FunctionId = model.FunctionId.GetValueOrDefault(),
            PhysicalFormId = model.PhysicalFormId.GetValueOrDefault(),
            ProjectId = model.ProjectId.GetValueOrDefault(),
            HazardClass = model.HazardClass.GetValueOrDefault(),
            DocumentsAvailable = model.DocumentsAvailable.GetValueOrDefault(),
            NetWeightGrams = model.NetWeightGrams,
            IngredientIds = model.IngredientIds,
        };
    }

    public static UpdateSampleCommand ToUpdateCommand(this SampleFormViewModel model, int id)
    {
        ArgumentNullException.ThrowIfNull(model);
        var fields = model.ToCreateCommand();
        return new UpdateSampleCommand
        {
            Id = id,
            RowVersion = DecodeRowVersion(model.RowVersion),
            RmName = fields.RmName,
            Category = fields.Category,
            Orientation = fields.Orientation,
            Source = fields.Source,
            SupplierId = fields.SupplierId,
            FunctionId = fields.FunctionId,
            PhysicalFormId = fields.PhysicalFormId,
            ProjectId = fields.ProjectId,
            HazardClass = fields.HazardClass,
            DocumentsAvailable = fields.DocumentsAvailable,
            NetWeightGrams = fields.NetWeightGrams,
            IngredientIds = fields.IngredientIds,
        };
    }

    /// <summary>"Fragrance · Woody" for fragrances, otherwise just the category.</summary>
    private static string CategoryText(SampleCategory category, FragranceOrientation? orientation) =>
        orientation is null ? BeeFormat.Display(category)! : $"{BeeFormat.Display(category)} · {BeeFormat.Display(orientation)}";

    private static SamplePieceRow ToPieceRow(SamplePieceDto p, bool canAct, DateOnly today, string? requestedBy, bool canRequest, bool seesWho)
    {
        var (state, tone) = p.State switch
        {
            PieceState.InStock => ("In stock", BadgeTone.Success),
            PieceState.CheckedOut => ("Checked out", BadgeTone.Info),
            PieceState.Depleted => ("Depleted", BadgeTone.Neutral),
            _ => ("Discarded", BadgeTone.Danger),
        };
        return new SamplePieceRow(
            $"#{p.Number.ToString(CultureInfo.InvariantCulture)}",
            p.SerialNumber,
            p.Batch,
            BeeFormat.Date(p.ReceivedOn),
            BeeFormat.Date(p.ExpiresOn),
            BeeFormat.Weight(p.ReceivedGrams),
            BeeFormat.Weight(p.RemainingGrams),
            state,
            tone,
            p.HeldBy is null ? BeeFormat.Missing : $"{p.HeldBy} since {BeeFormat.Date(p.HeldSince)}",
            p.Number,
            canAct && p.State == PieceState.InStock && requestedBy is null,
            canAct && p.State == PieceState.CheckedOut,
            p.State is PieceState.InStock or PieceState.CheckedOut && p.ExpiresOn < today,
            canRequest && p.State == PieceState.InStock && requestedBy is null,
            requestedBy is null ? null : seesWho ? $"Requested by {requestedBy}" : "Already requested");
    }

    /// <summary>A weight that isn't a number becomes 0, which the service refuses with a clear message.</summary>
    private static List<decimal> SplitWeights(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? []
            : [.. text.Split(_weightSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Select(w => decimal.TryParse(w, NumberStyles.Number, CultureInfo.InvariantCulture, out var grams) ? grams : 0m)];

    /// <summary>All rows as a single page, so a short read-only table can use &lt;bee-grid&gt;.</summary>
    private static PagedResult<T> OnePage<T>(IEnumerable<T> rows)
    {
        List<T> items = [.. rows];
        return new PagedResult<T>(items, items.Count, 1, Math.Max(items.Count, 1));
    }

    private static List<SelectListItem> ToOptions(IEnumerable<LookupItemDto> items) =>
        [.. items.Select(i => new SelectListItem(i.Name, i.Id.ToString(CultureInfo.InvariantCulture)))];

    /// <summary>A tampered or missing token gives an empty one, which the service treats as "changed by someone else".</summary>
    internal static byte[] DecodeRowVersion(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return [];
        }

        var buffer = new byte[value.Length];
        return Convert.TryFromBase64String(value, buffer, out var written) ? buffer[..written] : [];
    }
}
