using Beesline.BeeSample.SharedKernel.Auditing;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Samples;

/// <summary>A sample's Details page. Values are already formatted; null shows "Not recorded".</summary>
public sealed class SampleDetailsViewModel
{
    public required int Id { get; init; }

    public required string Code { get; init; }

    public required string RmName { get; init; }

    public required bool IsDiscarded { get; init; }

    /// <summary>"Discarded on 05-Dec-2026 by Nadia Ferro: past expiry."</summary>
    public string? DiscardNote { get; init; }

    // Details
    public required string Type { get; init; }

    public required string Category { get; init; }

    public string? Orientation { get; init; }

    public required string Source { get; init; }

    public required string Supplier { get; init; }

    public required string Function { get; init; }

    public required string PhysicalForm { get; init; }

    public required string Project { get; init; }

    public required string HazardClass { get; init; }

    public required string DocumentsAvailable { get; init; }

    public string? NetWeight { get; init; }

    public string? ShelfLocation { get; init; }

    public required string Received { get; init; }

    /// <summary>The latest delivery; the first reception date is kept (D3, proposed).</summary>
    public required string LastReceived { get; init; }

    /// <summary>The earliest expiry of the pieces in stock or checked out; each delivery has its own.</summary>
    public required string Expires { get; init; }

    /// <summary>"3 pieces expired", or null when no piece in stock or out is past its expiry.</summary>
    public string? Expired { get; init; }

    /// <summary>"68.40 g across 3 pieces in stock or checked out."</summary>
    public required string StockSummary { get; init; }

    public IReadOnlyList<SampleIngredientRow> Ingredients { get; init; } = [];

    /// <summary>Every piece on one page, for a read-only &lt;bee-grid&gt;.</summary>
    public required PagedResult<SamplePieceRow> Pieces { get; init; }

    public required PagedResult<SampleTransactionRow> Transactions { get; init; }

    public required PagedResult<SampleLocationRow> Locations { get; init; }

    public required AuditInfo Audit { get; init; }

    /// <summary>The user may edit, discard and restore (computed by the controller).</summary>
    public bool CanManage { get; init; }

    /// <summary>The user may receive a delivery: an active sample and the Manage permission.</summary>
    public bool CanReceive { get; init; }

    /// <summary>The Admin can discard pieces: the sample is active and has pieces in stock.</summary>
    public bool CanDiscardPieces { get; init; }

    /// <summary>Nothing has happened to the sample, so it can be deleted permanently (sample rule 7).</summary>
    public bool CanDelete { get; init; }
}

public sealed record SampleIngredientRow(int Id, string Code, string InciName);

public sealed record SamplePieceRow(
    string Number,
    string SerialNumber,
    string Batch,
    string Received,
    string Expires,
    string ReceivedGrams,
    string RemainingGrams,
    string State,
    BadgeTone Tone,
    string HeldBy,
    int Piece = 0,
    bool CanCheckOut = false,
    bool CanReturn = false,
    bool IsExpired = false,
    bool CanRequest = false,
    string? Note = null);

public sealed record SampleTransactionRow(string On, string Kind, string Grams, string Description, string LoggedBy);

public sealed record SampleLocationRow(string Since, string Location, string MovedBy, string Note);
