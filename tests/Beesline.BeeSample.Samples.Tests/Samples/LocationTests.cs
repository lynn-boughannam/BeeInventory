using Beesline.BeeSample.Samples.Application.Locations;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging.Abstractions;

namespace Beesline.BeeSample.Samples.Tests.Samples;

/// <summary>
/// The rack (Locations &amp; Stock) and moving a sample (location rule 4). Seeded: SL-0112 in G1-1 and the
/// discarded SL-0101 in G1-2; zero stock in G2-1 and H4-1; SL-0103 in J4-1; SL-0118 not shelved yet.
/// </summary>
public class LocationTests
{
    private static readonly DateOnly _today = new(2026, 12, 15);

    private readonly FakeSampleService.Store _store = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Rack_HasEveryCellWithItsZoneAndColour()
    {
        var rack = await Rack().GetRackAsync(Ct);

        rack.Cells.Count.ShouldBe(50);
        rack.Cells.Single(c => c.Cell == "G1").ShouldSatisfyAllConditions(
            c => c.Zone.ShouldBe("Extract"),
            c => c.Colour.ShouldBe("#66CCFF"));
        rack.Cells.Single(c => c.Cell == "F5").ShouldSatisfyAllConditions(
            c => c.Zone.ShouldBeNull(),
            c => c.Colour.ShouldBeNull(),
            c => c.Samples.ShouldBeEmpty());
    }

    [Fact]
    public async Task Rack_DiscardedSamplesAreListedButDontUseAPlace()
    {
        var g1 = (await Rack().GetRackAsync(Ct)).Cells.Single(c => c.Cell == "G1");

        g1.Samples.Select(s => (s.Code, s.Location, s.Stock)).ShouldBe(
            [("SL-0112", "G1-1", RackStock.Available), ("SL-0101", "G1-2", RackStock.Discarded)]);
        g1.PlacesUsed.ShouldBe(1);
        g1.HasZeroStock.ShouldBeFalse();
    }

    [Fact]
    public async Task Rack_ZeroStockTurnsTheDrawerRedAndIsCounted()
    {
        var rack = await Rack().GetRackAsync(Ct);

        rack.Cells.Where(c => c.HasZeroStock).Select(c => c.Cell).ShouldBe(["G2", "H4"], ignoreOrder: true);
        rack.Health.ShouldBe(new StockHealthDto(Available: 13, Zero: 2, Discarded: 2));
    }

    [Fact]
    public async Task Legend_ListsEachLettersZonesWithTheirLevels()
    {
        var legend = (await Rack().GetRackAsync(Ct)).Legend;

        legend.Select(r => r.Letter).ShouldBe(['A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J']);
        legend.Single(r => r.Letter == 'A').Entries.ShouldBe([new ShelfLegendEntryDto("Chemicals", "#FFE699", null)]);
        legend.Single(r => r.Letter == 'F').Entries.ShouldBe(
        [
            new ShelfLegendEntryDto("Organic", "#375623", "1–2"),
            new ShelfLegendEntryDto("Oils", "#FF6600", "3"),
            new ShelfLegendEntryDto("Not in the plan", null, "4–5"),
        ]);
        legend.Single(r => r.Letter == 'J').Entries[^1].ShouldBe(new ShelfLegendEntryDto("Not in the plan", null, "5"));
    }

    [Fact]
    public async Task Move_ToAFreeCell_RecordsTheLocationAndTransaction()
    {
        var result = await Samples().MoveAsync(Move(3, "F5", " Invented reason: reorganising. "), Ct);

        result.IsSuccess.ShouldBeTrue();
        var sample = await SampleAsync(3);
        sample.ShelfLocation.ShouldBe("F5");
        sample.Locations[0].ShouldBe(new SampleLocationDto(_today, "F5", "Nadia Ferro", "Invented reason: reorganising."));
        sample.Transactions[0].ShouldBe(new SampleTransactionDto(
            _today, "Moved", null, "Moved from J4-1 to F5: Invented reason: reorganising.", "Nadia Ferro"));
        var rack = await Rack().GetRackAsync(Ct);
        rack.Cells.Single(c => c.Cell == "F5").Samples.ShouldHaveSingleItem().Code.ShouldBe("SL-0103");
        rack.Cells.Single(c => c.Cell == "J4").Samples.ShouldBeEmpty();
    }

    [Fact]
    public async Task Move_IntoAnOccupiedCell_TakesItsNextFreePlace()
    {
        await Samples().MoveAsync(Move(3, "G1", "Invented reason."), Ct);

        (await SampleAsync(3)).ShelfLocation.ShouldBe("G1");
    }

    [Fact]
    public async Task Move_ToATakenPlace_IsRefusedOnTheField()
    {
        var result = await Samples().MoveAsync(Move(3, "G1-1", "Invented reason."), Ct);

        result.Errors.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            e => e.Field.ShouldBe("ShelfLocation"),
            e => e.Message.ShouldStartWith("G1-1 was just taken."));
    }

    [Fact]
    public async Task Move_WithinItsOwnCell_IsRefused()
    {
        var result = await Samples().MoveAsync(Move(3, "J4", "Invented reason."), Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("SL-0103 is already in J4. Choose another cell.");
    }

    [Fact]
    public async Task Move_WithoutReasonOrCell_ReportsBothFields()
    {
        var result = await Samples().MoveAsync(Move(3, string.Empty, "  "), Ct);

        result.Errors.Select(e => e.Field).ShouldBe(["Reason", "ShelfLocation"]);
        (await SampleAsync(3)).ShelfLocation.ShouldBe("J4-1");
    }

    [Theory]
    [InlineData(1, "Samples.Discarded")]
    [InlineData(18, "Samples.NotShelved")]
    public async Task Move_DiscardedOrUnshelvedSample_IsRefused(int id, string code)
    {
        var result = await Samples().MoveAsync(Move(id, "F5", "Invented reason."), Ct);

        result.Errors.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            e => e.Code.ShouldBe(code),
            e => e.Type.ShouldBe(ErrorType.Conflict));
    }

    [Fact]
    public async Task Move_AfterSomeoneElseChangedTheSample_IsRefused()
    {
        var stale = (await SampleAsync(3)).RowVersion;
        await Samples().MoveAsync(Move(3, "F5", "Invented reason."), Ct);

        var result = await Samples().MoveAsync(new MoveSampleCommand { SampleId = 3, RowVersion = stale, ShelfLocation = "F4", Reason = "Invented." }, Ct);

        result.Errors.ShouldHaveSingleItem().Code.ShouldBe("Samples.Changed");
    }

    private MoveSampleCommand Move(int id, string location, string reason) => new()
    {
        SampleId = id,
        RowVersion = _store.Snapshot().Single(s => s.Id == id).RowVersion,
        ShelfLocation = location,
        Reason = reason,
    };

    private FakeRackService Rack() => new(_store);

    private FakeSampleService Samples() =>
        new(_store, new StubUser("Nadia Ferro"), new StubClock(), NullLogger<FakeSampleService>.Instance);

    private async Task<SampleDetailsDto> SampleAsync(int id) => (await Samples().GetAsync(id, Ct)).Value;

    private sealed class StubUser(string name) : ICurrentUser
    {
        public bool IsAuthenticated => true;

        public string? UserId => "00000000-0000-0000-0000-00000000a001";

        public string? DisplayName => name;
    }

    private sealed class StubClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
    }
}
