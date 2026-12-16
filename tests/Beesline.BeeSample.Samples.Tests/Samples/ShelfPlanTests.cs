using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Tests.Samples;

/// <summary>Location rules: source first, then category, and for Fragrance the orientation; the first cell with room is suggested.</summary>
public class ShelfPlanTests
{
    private static readonly ShelfPlan _plan = FakeShelfPlan.Plan;

    [Theory]
    [InlineData(SampleSource.Natural, SampleCategory.Fragrance, FragranceOrientation.Woody, "Natural")]
    [InlineData(SampleSource.Organic, SampleCategory.Extract, null, "Organic")]
    [InlineData(SampleSource.Synthetic, SampleCategory.Fragrance, FragranceOrientation.Woody, "Fragrance · Woody")]
    [InlineData(SampleSource.Synthetic, SampleCategory.Wax, null, "Wax")]
    [InlineData(SampleSource.Synthetic, SampleCategory.EssentialOils, null, "Essential Oils")]
    public void ZoneFor_SourceThenCategoryThenOrientation(
        SampleSource source, SampleCategory category, FragranceOrientation? orientation, string zone)
    {
        _plan.ZoneFor(source, category, orientation)!.Name.ShouldBe(zone);
    }

    [Fact]
    public void Zones_EveryCellBelongsToOneZoneAtMost()
    {
        var cells = _plan.Zones.SelectMany(z => z.Cells).ToList();

        cells.Distinct().Count().ShouldBe(cells.Count);
    }

    [Fact]
    public void Suggest_FirstCellFull_TakesTheNextCellOfTheZone()
    {
        var natural = _plan.ZoneFor(SampleSource.Natural, SampleCategory.Oils, null)!;
        ShelfAddress[] fullC1 = [new('C', 1, null), .. Enumerable.Range(1, 5).Select(s => new ShelfAddress('C', 1, s))];

        ShelfPlan.Suggest(natural, fullC1).ToString().ShouldBe("C2");
    }

    [Fact]
    public void Suggest_ZoneFull_SuggestsNothing()
    {
        var oils = _plan.ZoneFor(SampleSource.Synthetic, SampleCategory.Oils, null)!;
        ShelfAddress[] fullF3 = [new('F', 3, null), .. Enumerable.Range(1, 5).Select(s => new ShelfAddress('F', 3, s))];

        ShelfPlan.Suggest(oils, fullF3).ShouldBeNull();
    }
}
