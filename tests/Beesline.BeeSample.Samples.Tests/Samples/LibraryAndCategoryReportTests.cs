using Beesline.BeeSample.Samples.Application.Reports;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.SharedKernel.Time;

namespace Beesline.BeeSample.Samples.Tests.Samples;

/// <summary>
/// Library status and Category deep-dive on the seeded library: 16 active samples (SL-0101 and SL-0117 are
/// discarded); SL-0106 and SL-0114 have nothing left and SL-0118 was never received; 6 have a return logged.
/// The 6 fragrances are one per orientation; 3 of them have been used (Woody, Fruity, Spicy).
/// </summary>
public class LibraryAndCategoryReportTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LibraryStatus_CountsActiveAvailableZeroAndUsed()
    {
        var report = await Service().GetLibraryStatusAsync(Ct);

        (report.Active, report.Discarded).ShouldBe((16, 2));
        (report.Available, report.ZeroStock).ShouldBe((13, 3));
        report.Used.ShouldBe(6);
    }

    [Fact]
    public async Task LibraryStatus_ChartsAndFindings()
    {
        var report = await Service().GetLibraryStatusAsync(Ct);

        report.ByCategory.Count.ShouldBe(8);
        report.ByCategory[0].ShouldBe(new ReportShareDto("Fragrance", 6, 6.0 / 16));
        report.ByCategory.Sum(c => c.Count).ShouldBe(16);
        report.TopSuppliers.Sum(c => c.Count).ShouldBe(16);
        report.TopLocationCategories.Sum(c => c.Count).ShouldBe(16);
        report.Findings.Select(f => f.Title).ShouldBe(["Top category", "Top supplier", "Top location category", "Top function"]);
        report.Findings[0].Text.ShouldBe("Fragrance, with 6 of the 16 active samples.");
    }

    [Fact]
    public async Task Category_Fragrance_SharesUseAndSubcategoriesByOrientation()
    {
        var report = await CategoryAsync(new CategoryReportQuery(SampleCategory.Fragrance, null, null));

        report.Category.ShouldBe("Fragrance");
        report.InScope.ShouldBe(6);
        (report.LibraryCount, report.LibraryTotal).ShouldBe((6, 16));
        (report.ReceiptsCount, report.ReceiptsTotal).ShouldBe((6, 15));
        report.Used.ShouldBe(3);
        report.Subcategories.Select(s => (s.Label, s.Count, s.Used)).ShouldBe(
        [
            ("Citrus", 1, 0), ("Floral", 1, 0), ("Fruity", 1, 1), ("Oriental", 1, 0), ("Spicy", 1, 1), ("Woody", 1, 1),
        ]);
    }

    [Fact]
    public async Task Category_Findings_BestNeverUsedLargestAndStocking()
    {
        var report = await CategoryAsync(new CategoryReportQuery(SampleCategory.Fragrance, null, null));

        report.Findings.ShouldBe(
        [
            new ReportFindingDto("Best used", "Fruity samples are the most used, at 100%."),
            new ReportFindingDto("Never used", "Citrus, Floral, Oriental have never been used."),
            new ReportFindingDto("Largest holding", "Citrus is the biggest subcategory with 1 sample."),
            new ReportFindingDto("Stocking", "Over- and under-stocking is shown when at least 3 subcategories have 5 or more samples each."),
        ]);
    }

    [Fact]
    public async Task Category_WithoutSubcategories_GroupsAsUnspecified()
    {
        var report = await CategoryAsync(new CategoryReportQuery(SampleCategory.Chemicals, null, null));

        report.Subcategories.ShouldBe([new SubcategoryUseDto("Unspecified", 3, 1)]);
    }

    [Fact]
    public async Task Category_DateRange_ScopesSamplesAndReceiptsButNotTheLibraryShare()
    {
        var report = await CategoryAsync(new CategoryReportQuery(SampleCategory.Fragrance, new DateOnly(2026, 6, 20), new DateOnly(2026, 7, 31)));

        report.InScope.ShouldBe(1);
        (report.ReceiptsCount, report.ReceiptsTotal).ShouldBe((1, 4));
        (report.LibraryCount, report.LibraryTotal).ShouldBe((6, 16));
    }

    [Fact]
    public async Task Category_NothingInScope_SaysSo()
    {
        var report = await CategoryAsync(new CategoryReportQuery(SampleCategory.Fragrance, new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31)));

        report.InScope.ShouldBe(0);
        report.Findings.ShouldBe([new ReportFindingDto("Nothing in scope", "No Fragrance samples are in scope.")]);
    }

    [Fact]
    public async Task Category_EndBeforeStart_IsRefused()
    {
        var result = await Service().GetCategoryAsync(
            new CategoryReportQuery(SampleCategory.Fragrance, new DateOnly(2026, 8, 1), new DateOnly(2026, 7, 1)), Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe("ReceivedTo");
    }

    [Fact]
    public void Stocking_RanksUseAgainstSizeAmongLargeSubcategories()
    {
        // Used %: C 83, B 75, A 20, D 20 (ranks 1–4). Size: A 10, B 8, C 6, D 5 (ranks 1–4). E has too few samples.
        var stocking = FakeReportService.Stocking(
        [
            new("A", 10, 2), new("B", 8, 6), new("C", 6, 5), new("D", 5, 1), new("E", 3, 0),
        ]);

        stocking.ShouldNotBeNull();
        stocking.Value.Over.ShouldBe(["A"]);
        stocking.Value.Under.ShouldBe(["C"]);
    }

    [Fact]
    public void Stocking_FewerThanThreeLargeSubcategories_IsNotJudged()
    {
        FakeReportService.Stocking([new("A", 10, 2), new("B", 8, 6), new("C", 4, 4)]).ShouldBeNull();
    }

    private static async Task<CategoryReportDto> CategoryAsync(CategoryReportQuery query) =>
        (await Service().GetCategoryAsync(query, Ct)).Value;

    private static FakeReportService Service() => new(new FakeSampleService.Store(), new StubClock());

    private sealed class StubClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
    }
}
