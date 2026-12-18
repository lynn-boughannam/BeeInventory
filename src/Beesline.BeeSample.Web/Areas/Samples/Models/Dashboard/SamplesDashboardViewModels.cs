using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Dashboard;

/// <summary>Everything the Samples dashboard widgets draw. Built once per page and shared by the widgets.</summary>
public sealed record SamplesDashboardViewModel
{
    /// <summary>The Admin sees everyone's requests, pieces out and activity; a formulator only their own.</summary>
    public required bool CanManage { get; init; }

    public required string Active { get; init; }

    public required string ActiveCaption { get; init; }

    public required string ZeroStock { get; init; }

    public required string ZeroStockCaption { get; init; }

    public required string Discarded { get; init; }

    public required string PendingRequests { get; init; }

    public required string PendingCaption { get; init; }

    public required string CheckedOut { get; init; }

    public required string CheckedOutCaption { get; init; }

    public required KpiTone CheckedOutTone { get; init; }

    /// <summary>Available against zero stock.</summary>
    public required IReadOnlyList<BarItem> StockHealth { get; init; }

    public required IReadOnlyList<BarItem> ByCategory { get; init; }

    /// <summary>Pieces out, grouped by who has them; the person with the longest-out piece first.</summary>
    public required IReadOnlyList<HolderViewModel> Holders { get; init; }

    public required IReadOnlyList<ActivityRowViewModel> Activity { get; init; }
}

/// <summary>A formulator and the pieces they have.</summary>
public sealed record HolderViewModel(string Name, string PiecesText, IReadOnlyList<HeldPieceViewModel> Pieces);

/// <summary>One piece out. <see cref="Tone"/> is set once it is late (10 days) or overdue (14 days).</summary>
public sealed record HeldPieceViewModel(int SampleId, string SampleCode, string RmName, string PieceText, string Remaining, string Out, BadgeTone? Tone);

/// <summary>One history entry.</summary>
public sealed record ActivityRowViewModel(string On, int SampleId, string SampleCode, string RmName, string Kind, string Description, string By);
