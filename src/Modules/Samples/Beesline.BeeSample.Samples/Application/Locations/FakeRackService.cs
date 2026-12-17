using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Application.Locations;

/// <summary>
/// Stage A (FEATURE_STANDARD §7): the rack drawn from the in-memory samples and the design's shelf plan. Stage B
/// reads the same from the database and the plan the Admin keeps in System Settings.
/// </summary>
internal sealed class FakeRackService(FakeSampleService.Store store) : IRackService
{
    private const char FirstLetter = 'A';
    private const char LastLetter = 'J';
    private const int Levels = 5;

    public Task<RackDto> GetRackAsync(CancellationToken ct)
    {
        var plan = FakeShelfPlan.Plan;
        var placed = store.Snapshot()
            .Select(s => ShelfAddress.TryParse(s.ShelfLocation, out var address) ? (Sample: s, Address: address) : default)
            .Where(x => x.Sample is not null)
            .ToLookup(x => x.Address.Cell);

        var cells = new List<RackCellDto>();
        for (var level = 1; level <= Levels; level++)
        {
            for (var letter = FirstLetter; letter <= LastLetter; letter++)
            {
                var cell = new ShelfAddress(letter, level, null);
                var zone = plan.ZoneOf(cell);
                var samples = placed[cell]
                    .OrderBy(x => x.Address.Sublevel ?? 0)
                    .ThenBy(x => x.Sample.Code, StringComparer.Ordinal)
                    .Select(x => ToRackSample(x.Sample, x.Address))
                    .ToList();
                cells.Add(new RackCellDto(cell.ToString(), letter, level, zone?.Name, zone?.Colour, samples));
            }
        }

        var onRack = cells.SelectMany(c => c.Samples).ToList();
        var health = new StockHealthDto(
            onRack.Count(s => s.Stock == RackStock.Available),
            onRack.Count(s => s.Stock == RackStock.Zero),
            onRack.Count(s => s.Stock == RackStock.Discarded));
        return Task.FromResult(new RackDto(cells, Legend(plan), health));
    }

    private static RackSampleDto ToRackSample(SampleDetailsDto s, ShelfAddress address) => new(
        s.Id,
        s.Code,
        s.RmName,
        s.Category == SampleCategory.EssentialOils ? "Essential Oils" : s.Category.ToString(),
        address.ToString(),
        s.RemainingGrams,
        s.Pieces.Count(p => p.State is PieceState.InStock or PieceState.CheckedOut),
        s.Status == SampleStatus.Discarded ? RackStock.Discarded : s.RemainingGrams == 0 ? RackStock.Zero : RackStock.Available);

    /// <summary>Per letter: each zone with the levels it takes there, then the levels outside the plan.</summary>
    private static List<ShelfLegendRowDto> Legend(ShelfPlan plan)
    {
        var rows = new List<ShelfLegendRowDto>();
        for (var letter = FirstLetter; letter <= LastLetter; letter++)
        {
            var entries = plan.Zones
                .Select(z => (Zone: z, Levels: z.Cells.Where(c => c.Letter == letter).Select(c => c.Level).Order().ToList()))
                .Where(x => x.Levels.Count > 0)
                .OrderBy(x => x.Levels[0])
                .Select(x => new ShelfLegendEntryDto(x.Zone.Name, x.Zone.Colour, LevelText(x.Levels)))
                .ToList();
            var outside = Enumerable.Range(1, Levels)
                .Where(level => plan.ZoneOf(new ShelfAddress(letter, level, null)) is null)
                .ToList();
            if (outside.Count > 0)
            {
                entries.Add(new ShelfLegendEntryDto("Not in the plan", null, LevelText(outside)));
            }

            rows.Add(new ShelfLegendRowDto(letter, entries));
        }

        return rows;
    }

    /// <summary>Null for the whole letter, "3" for one level, "4–5" for a run.</summary>
    private static string? LevelText(List<int> levels) =>
        levels.Count == Levels ? null
        : levels.Count == 1 ? levels[0].ToString(System.Globalization.CultureInfo.InvariantCulture)
        : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{levels[0]}–{levels[^1]}");
}
