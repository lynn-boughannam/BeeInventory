using Beesline.BeeSample.Samples.Application.Reports;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging.Abstractions;

namespace Beesline.BeeSample.Samples.Tests.Samples;

/// <summary>
/// The Expiry report on the seeded library, today 15-Dec-2026. In scope: the 15 active samples that have been
/// received (SL-0102 … SL-0116). Expired: SL-0103 (Natural essential oil, hazardous, expired 23-Nov-2026).
/// Expiring within 90 days: SL-0105, SL-0109 and SL-0102. Everything was received in 2026.
/// </summary>
public class ExpiryReportTests
{
    private readonly FakeSampleService.Store _store = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Expiry_WholeLibrary_CountsScopeExpiredAndExpiringSoon()
    {
        var report = await ReportAsync(new ExpiryReportQuery(null, null, 2026));

        report.InScope.ShouldBe(15);
        report.Expired.ShouldBe(1);
        report.ExpiringSoon.ShouldBe(3);
        report.SoonBefore.ShouldBe(new DateOnly(2027, 3, 15));
        report.ExpiredByLocation.ShouldBe([new ReportShareDto("Natural", 1, 1.0)]);
        report.ExpiredByCategory.ShouldBe([new ReportShareDto("Essential Oils", 1, 1.0)]);
        report.ExpiredByHazard.ShouldBe([new ReportShareDto("Hazardous", 1, 1.0)]);
    }

    [Fact]
    public async Task Expiry_Findings_NameTheLargestGroupAndTheNextExpiry()
    {
        var findings = (await ReportAsync(new ExpiryReportQuery(null, null, 2026))).Findings;

        findings.ShouldBe(
        [
            new ReportFindingDto("Most expired", "Natural holds 1 of the 1 expired sample."),
            new ReportFindingDto("Coming up", "3 samples expire in the next 90 days, the first on 15-Jan-2027."),
            new ReportFindingDto("Shift in intake", "Every sample in scope was received in or after 2026, so there is no older and recent intake to compare."),
        ]);
    }

    [Fact]
    public async Task Expiry_ReceptionDateRange_NarrowsTheScope()
    {
        var report = await ReportAsync(new ExpiryReportQuery(new DateOnly(2026, 6, 20), new DateOnly(2026, 7, 31), 2026));

        report.InScope.ShouldBe(4);
        report.Expired.ShouldBe(1);
    }

    [Fact]
    public async Task Expiry_EndBeforeStart_IsRefusedOnTheEndField()
    {
        var result = await Service().GetExpiryAsync(new ExpiryReportQuery(new DateOnly(2026, 8, 1), new DateOnly(2026, 7, 1), 2026), Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe(nameof(ExpiryReportQuery.ReceivedTo));
    }

    [Fact]
    public async Task Expiry_DiscardedAndZeroStockSamples_AreNotExpired()
    {
        var report = await ReportAsync(new ExpiryReportQuery(null, null, 2026));

        // SL-0101 and SL-0117 are discarded; SL-0106 and SL-0114 have nothing left, so nothing of them can expire.
        report.InScope.ShouldBe(15);
        report.Expired.ShouldBe(1);
    }

    [Fact]
    public async Task Expiry_WithAnOlderIntake_ComparesTheCategoryMix()
    {
        await ReceiveKelpIn2025Async();

        var report = await ReportAsync(new ExpiryReportQuery(null, null, 2026));

        report.InScope.ShouldBe(16);
        (report.Older, report.Recent).ShouldBe((1, 15));
        report.Expired.ShouldBe(2);
        report.ExpiredByLocation.Select(s => s.Label).ShouldBe(["Natural", "Organic"]);
        report.CategoryMix.Single(m => m.Label == "Extract").ShouldSatisfyAllConditions(
            m => m.OlderShare.ShouldBe(1.0),
            m => m.RecentShare.ShouldBe(1.0 / 15, tolerance: 1e-9));
        report.Findings[2].ShouldBe(new ReportFindingDto("Shift in intake", "Extract went from 100% to 7% of receipts after the 2026 split."));
    }

    [Fact]
    public async Task Expiry_ManyGroups_KeepsTheTopFourAndGroupsTheRestAsOther()
    {
        var report = await ReportAsync(new ExpiryReportQuery(null, null, 2026));

        report.CategoryMix.Count.ShouldBe(FakeReportService.TopEntries);
        report.CategoryMix[^1].Label.ShouldBe("Other");
        report.CategoryMix.Sum(m => m.RecentShare).ShouldBe(1.0, tolerance: 1e-9);
    }

    [Theory]
    [InlineData(2, "Natural")]
    [InlineData(10, "Organic")]
    [InlineData(6, "Fragrance · Fruity")]
    [InlineData(8, "Chemicals")]
    public async Task LocationCategory_SourceFirstThenOrientationThenCategory(int index, string expected)
    {
        var sample = (await Samples().GetAsync(index + 1, Ct)).Value;

        FakeReportService.LocationCategory(sample).ShouldBe(expected);
    }

    private async Task ReceiveKelpIn2025Async()
    {
        var kelp = (await Samples().GetAsync(18, Ct)).Value;
        var result = await Samples().ReceiveAsync(
            new ReceiveDeliveryCommand
            {
                SampleId = 18,
                RowVersion = kelp.RowVersion,
                ReceivedOn = new DateOnly(2025, 3, 1),
                ExpiresOn = new DateOnly(2026, 9, 1),
                Batch = "B-OLD-1",
                QuantityGrams = 50m,
                PieceCount = 2,
                ShelfLocation = "F1",
            },
            Ct);
        result.IsSuccess.ShouldBeTrue();
    }

    private async Task<ExpiryReportDto> ReportAsync(ExpiryReportQuery query) => (await Service().GetExpiryAsync(query, Ct)).Value;

    private FakeReportService Service() => new(_store, new StubClock());

    private FakeSampleService Samples() =>
        new(_store, new StubUser(), new StubClock(), NullLogger<FakeSampleService>.Instance);

    private sealed class StubUser : ICurrentUser
    {
        public bool IsAuthenticated => true;

        public string? UserId => "00000000-0000-0000-0000-00000000a001";

        public string? DisplayName => "Nadia Ferro";
    }

    private sealed class StubClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
    }
}
