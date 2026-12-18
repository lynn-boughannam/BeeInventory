using Beesline.BeeSample.Samples.Application.Dashboard;
using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging.Abstractions;

namespace Beesline.BeeSample.Samples.Tests.Samples;

/// <summary>
/// Dashboard figures on the seeded library: 16 active samples, 3 with nothing left, 2 discarded; requests #3
/// (Omar), #4 (Lea) and #5 (Rina) pending; pieces out with Rina, Omar, Joel and Lea. Today is 15-Dec-2026.
/// </summary>
public class DashboardTests
{
    private readonly FakeSampleService.Store _store = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Admin_SeesLibraryFiguresAndEveryonesRequestsAndPieces()
    {
        var dashboard = await Service("Nadia Ferro").GetAsync(everyone: true, Ct);

        (dashboard.Active, dashboard.Available, dashboard.ZeroStock, dashboard.Discarded).ShouldBe((16, 13, 3, 2));
        dashboard.PendingRequests.ShouldBe(3);
        dashboard.CheckedOut.Select(p => p.HeldBy).ShouldBe(["Rina Takeda", "Omar Selim", "Joel Marsh", "Lea Brandt"], ignoreOrder: true);
        dashboard.CheckedOut.Select(p => p.DaysOut).ShouldBeInOrder(SortDirection.Descending);
    }

    [Fact]
    public async Task Formulator_SeesOnlyTheirOwnRequestsAndPiecesAndNoActivity()
    {
        var dashboard = await Service("Rina Takeda").GetAsync(everyone: false, Ct);

        dashboard.Active.ShouldBe(16);
        dashboard.PendingRequests.ShouldBe(1);
        dashboard.CheckedOut.ShouldHaveSingleItem().SampleCode.ShouldBe("SL-0102");
        dashboard.RecentActivity.ShouldBeEmpty();
    }

    [Fact]
    public async Task ByCategory_ListsEveryActiveSample()
    {
        var dashboard = await Service("Nadia Ferro").GetAsync(everyone: true, Ct);

        dashboard.ByCategory.Sum(c => c.Count).ShouldBe(16);
        dashboard.ByCategory[0].Label.ShouldBe("Fragrance");
        dashboard.ByCategory.Count.ShouldBeLessThanOrEqualTo(FakeDashboardService.CategoriesShown);
    }

    [Fact]
    public async Task RecentActivity_IsTheLatestEntriesNewestFirst()
    {
        var dashboard = await Service("Nadia Ferro").GetAsync(everyone: true, Ct);

        dashboard.RecentActivity.Count.ShouldBe(FakeDashboardService.ActivityShown);
        dashboard.RecentActivity.Select(a => a.On).ShouldBeInOrder(SortDirection.Descending);
        var latest = _store.Snapshot().SelectMany(s => s.Transactions).Max(t => t.On);
        dashboard.RecentActivity[0].On.ShouldBe(latest);
    }

    [Fact]
    public async Task GivingAPiece_ShowsAtOnce()
    {
        (await Requests("Nadia Ferro").GiveAsync(5, null, Ct)).IsSuccess.ShouldBeTrue();

        var dashboard = await Service("Nadia Ferro").GetAsync(everyone: true, Ct);

        dashboard.PendingRequests.ShouldBe(2);
        dashboard.CheckedOut.Count.ShouldBe(5);
        dashboard.RecentActivity[0].Kind.ShouldBe("Checked out");
        dashboard.RecentActivity[0].SampleCode.ShouldBe("SL-0104");
    }

    private FakeDashboardService Service(string user) => new(_store, Requests(user));

    private FakeRequestService Requests(string user) =>
        new(_store, new StubUser(user), new StubClock(), NullLogger<FakeRequestService>.Instance);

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
