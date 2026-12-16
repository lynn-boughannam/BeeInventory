using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Tests.Samples;

/// <summary>Receiving rules 1, 2 and 7, and the rack addresses of location rule 2.</summary>
public class DeliverySplitTests
{
    [Fact]
    public void Equal_UnevenQuantity_LastPieceTakesTheRounding()
    {
        DeliverySplit.Equal(100m, 3).ShouldBe([33.33m, 33.33m, 33.34m]);
    }

    [Fact]
    public void Equal_EvenQuantity_GivesEqualPieces()
    {
        DeliverySplit.Equal(100m, 4).ShouldBe([25m, 25m, 25m, 25m]);
    }

    [Theory]
    [InlineData(0.1, 7)]
    [InlineData(1234.56, 500)]
    [InlineData(10, 1)]
    public void Equal_AnyValidSplit_AddsUpExactly(decimal total, int pieces)
    {
        var weights = DeliverySplit.Equal(total, pieces);

        weights.Count.ShouldBe(pieces);
        weights.Sum().ShouldBe(total);
        weights.ShouldAllBe(w => w >= DeliverySplit.Step);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(10.001, 1)]
    [InlineData(10, 0)]
    [InlineData(10, 501)]
    [InlineData(0.05, 6)]
    public void Equal_InvalidDelivery_Throws(decimal total, int pieces)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => DeliverySplit.Equal(total, pieces));
    }

    [Fact]
    public void AddsUpTo_WeightsOffByOneHundredth_IsFalse()
    {
        DeliverySplit.AddsUpTo(100m, [50m, 49.99m]).ShouldBeFalse();
        DeliverySplit.AddsUpTo(100m, [50m, 50m]).ShouldBeTrue();
    }

    [Theory]
    [InlineData("G3", 'G', 3, null)]
    [InlineData(" g3-2 ", 'G', 3, 2)]
    [InlineData("J5-5", 'J', 5, 5)]
    public void TryParse_ValidAddress_ReadsLetterLevelAndSublevel(string text, char letter, int level, int? sublevel)
    {
        ShelfAddress.TryParse(text, out var address).ShouldBeTrue();

        address.ShouldBe(new ShelfAddress(letter, level, sublevel));
    }

    [Theory]
    [InlineData("K3")]
    [InlineData("G6")]
    [InlineData("G3-6")]
    [InlineData("G3-")]
    [InlineData("")]
    [InlineData(null)]
    public void TryParse_OutsideTheRack_IsFalse(string? text)
    {
        ShelfAddress.TryParse(text, out _).ShouldBeFalse();
    }

    [Fact]
    public void PlaceAmong_EmptyCell_TakesTheCellWithoutSublevel()
    {
        new ShelfAddress('G', 3, null).PlaceAmong([new('G', 4, null)]).ShouldBe(new ShelfAddress('G', 3, null));
    }

    [Fact]
    public void PlaceAmong_CellInUse_TakesTheLowestFreeSublevel()
    {
        new ShelfAddress('G', 3, null).PlaceAmong([new('G', 3, null), new('G', 3, 1), new('G', 3, 3)])
            .ShouldBe(new ShelfAddress('G', 3, 2));
    }

    [Fact]
    public void CellsWithRoom_EmptyRack_OffersAllFiftyCellsEmpty()
    {
        var cells = ShelfAddress.CellsWithRoom([]).ToList();

        cells.Count.ShouldBe(50);
        cells[0].ShouldBe(new ShelfCellRoom(new('A', 1, null), 0, new('A', 1, null)));
        cells[^1].Cell.ToString().ShouldBe("J5");
    }

    [Fact]
    public void CellsWithRoom_CellInUse_ShowsUsedPlacesAndWhereTheNextGoes()
    {
        var g3 = ShelfAddress.CellsWithRoom([new('G', 3, null), new('G', 3, 1)]).Single(c => c.Cell.ToString() == "G3");

        g3.Used.ShouldBe(2);
        g3.Next.ToString().ShouldBe("G3-2");
    }

    [Fact]
    public void CellsWithRoom_FullCell_IsLeftOut()
    {
        ShelfAddress[] full = [new('G', 3, null), .. Enumerable.Range(1, 5).Select(s => new ShelfAddress('G', 3, s))];

        var cells = ShelfAddress.CellsWithRoom(full).ToList();

        cells.Count.ShouldBe(49);
        cells.ShouldNotContain(c => c.Cell.ToString() == "G3");
    }

    [Fact]
    public void PlaceAmong_ChosenSublevelTaken_IsRefused()
    {
        new ShelfAddress('G', 3, 2).PlaceAmong([new('G', 3, 2)]).ShouldBeNull();
    }

    [Fact]
    public void PlaceAmong_FullCell_IsRefused()
    {
        List<ShelfAddress> full = [new('G', 3, null), .. Enumerable.Range(1, 5).Select(s => new ShelfAddress('G', 3, s))];

        new ShelfAddress('G', 3, null).PlaceAmong(full).ShouldBeNull();
    }

    [Fact]
    public void ToString_WithAndWithoutSublevel_UsesRackNotation()
    {
        new ShelfAddress('G', 3, null).ToString().ShouldBe("G3");
        new ShelfAddress('G', 3, 2).ToString().ShouldBe("G3-2");
    }
}
