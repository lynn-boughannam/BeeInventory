using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Locations;

/// <summary>
/// Locations &amp; Stock (read-only for everyone): the category legend, the rack and the stock health counts, or
/// one drawer's samples when <see cref="Shelf"/> is set (?shelf=G1).
/// </summary>
public sealed class LocationsIndexViewModel
{
    public required IReadOnlyList<RackDrawer> Drawers { get; init; }

    public required IReadOnlyList<LegendRow> Legend { get; init; }

    public required int Healthy { get; init; }

    public required int ZeroStock { get; init; }

    public required int Discarded { get; init; }

    public ShelfViewModel? Shelf { get; init; }
}

/// <summary>What one letter holds: "F" with Organic (1–2), Oils (3), Not in the plan (4–5).</summary>
public sealed record LegendRow(char Letter, IReadOnlyList<LegendEntry> Entries);

public sealed record LegendEntry(string Text, string? Colour);

/// <summary>One drawer opened: "Shelf G1 (Extract)", "2 of 6 places used" and its samples.</summary>
public sealed class ShelfViewModel
{
    public required string Title { get; init; }

    public string? Colour { get; init; }

    public required string Places { get; init; }

    public required PagedResult<ShelfSampleRow> Samples { get; init; }
}

public sealed record ShelfSampleRow(
    int Id, string Code, string RmName, string Category, string Place, string Remaining, int Pieces, HealthDot Dot, string Status, BadgeTone Tone);
