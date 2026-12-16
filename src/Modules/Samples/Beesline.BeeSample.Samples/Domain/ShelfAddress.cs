using System.Globalization;
using System.Text.RegularExpressions;

namespace Beesline.BeeSample.Samples.Domain;

/// <summary>
/// A place on the raw-material rack: letter A–J, level 1–5 and an optional sublevel 1–5, written G3 or G3-2.
/// A cell holds up to 6 samples: one without a sublevel and one per sublevel (location rule 2).
/// </summary>
public readonly partial record struct ShelfAddress(char Letter, int Level, int? Sublevel)
{
    public const int MaxSublevel = 5;

    /// <summary>The same cell with no sublevel, for example G3 for G3-2.</summary>
    public ShelfAddress Cell => this with { Sublevel = null };

    public static bool TryParse(string? text, out ShelfAddress address)
    {
        address = default;
        var match = Pattern().Match(text?.Trim() ?? string.Empty);
        if (!match.Success)
        {
            return false;
        }

        int? sublevel = match.Groups[3].Success ? int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture) : null;
        address = new ShelfAddress(
            char.ToUpperInvariant(match.Groups[1].Value[0]), int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture), sublevel);
        return true;
    }

    /// <summary>
    /// Where a new sample goes in this cell, given the addresses already used there: no sublevel if that is free,
    /// otherwise the lowest free sublevel. A chosen sublevel must be free. Null when the place is taken or the cell is full.
    /// </summary>
    public ShelfAddress? PlaceAmong(IEnumerable<ShelfAddress> occupied)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        var cell = Cell;
        var taken = occupied.Where(a => a.Cell == cell).Select(a => a.Sublevel).ToHashSet();
        if (Sublevel is not null)
        {
            return taken.Contains(Sublevel) ? null : this;
        }

        if (!taken.Contains(null))
        {
            return cell;
        }

        var free = Enumerable.Range(1, MaxSublevel).FirstOrDefault(s => !taken.Contains(s));
        return free == 0 ? null : cell with { Sublevel = free };
    }

    /// <summary>
    /// Every cell of the rack that can still take a sample, A1 to J5, with how many places are used and where
    /// the next sample would go. Full cells are left out.
    /// </summary>
    public static IEnumerable<ShelfCellRoom> CellsWithRoom(IEnumerable<ShelfAddress> occupied)
    {
        ArgumentNullException.ThrowIfNull(occupied);
        var byCell = occupied.ToLookup(a => a.Cell);
        for (var letter = 'A'; letter <= 'J'; letter++)
        {
            for (var level = 1; level <= 5; level++)
            {
                var cell = new ShelfAddress(letter, level, null);
                var used = byCell[cell].ToList();
                if (cell.PlaceAmong(used) is { } next)
                {
                    yield return new ShelfCellRoom(cell, used.Select(a => a.Sublevel).Distinct().Count(), next);
                }
            }
        }
    }

    public override string ToString() => Sublevel is null
        ? string.Create(CultureInfo.InvariantCulture, $"{Letter}{Level}")
        : string.Create(CultureInfo.InvariantCulture, $"{Letter}{Level}-{Sublevel}");

    [GeneratedRegex("^([A-Ja-j])([1-5])(?:-([1-5]))?$")]
    private static partial Regex Pattern();
}
