using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.Infrastructure.Notifications;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>
/// The notification bell and sidebar dots on invented data (Stage A). Seeded: requests #3 (Omar), #4 (Lea, expired
/// piece) and #5 (Rina) pending; four pieces out since mid-2026, so all overdue on the real clock.
/// </summary>
public sealed class NotificationPagesTests
{
    private const string Requests = "/Samples/Requests";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Admin_SeesWaitingRequestsAndEveryonesOverdueCheckouts()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.ShouldContain("<span class=\"bell-dot\" aria-hidden=\"true\"></span>");
        html.ShouldContain("7 waiting");
        html.ShouldContain("Waiting on you · 3");
        html.ShouldContain("<span class=\"t\">Lea Brandt asked for SL-0103 #3</span><span class=\"d\">Glacier Mint Oil · 25.00 g left · expired</span>");
        html.ShouldContain("<span class=\"bee-bell-meta\">Give</span>");
        html.ShouldContain("Checkouts · 4");
        html.ShouldContain("<span class=\"t\">SL-0109 #2 with Joel Marsh</span>");
        html.ShouldContain($"class=\"bee-bell-row tone-late\" href=\"{Requests}\"");
        html.ShouldContain("Requests &amp; Checkouts</span> <span class=\"dot\" aria-hidden=\"true\"></span>");
    }

    [Fact]
    public async Task Formulator_SeesOnlyTheirOwnOverduePiece()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.ShouldContain("1 waiting");
        html.ShouldContain("<span class=\"t\">SL-0102 #2 is overdue</span><span class=\"d\">Cedar Mist Base · please return it</span>");
        html.ShouldNotContain("Waiting on you");
        html.ShouldNotContain("Joel Marsh");
    }

    [Fact]
    public async Task WithdrawnRequest_ShowsForTheAdminAsCancelledToday()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();
        var page = await client.GetStringAsync(Requests, Ct);
        using var cancel = await client.PostAsync($"{Requests}/Cancel/5", new FormUrlEncodedContent(
            [new("__RequestVerificationToken", WebFactory.AntiforgeryToken(page))]), Ct);
        cancel.IsSuccessStatusCode.ShouldBeFalse();

        using var scope = factory.Services.CreateScope();
        var admin = TestUsers.Find("admin")!.ToPrincipal();
        var groups = new List<NotificationGroup>();
        foreach (var contributor in scope.ServiceProvider.GetServices<INotificationContributor>())
        {
            groups.AddRange(await contributor.GetAsync(admin, Ct));
        }

        var cancelled = groups.Single(g => g.Title == "Cancelled requests").Items.ShouldHaveSingleItem();
        cancelled.ShouldBe(new NotificationItem(
            "Rina Takeda withdrew a request", "SL-0104 #1 · Sunbleached Cotton Wax", "Today", NotificationTone.Info, Requests));
        groups.Single(g => g.Title == "Waiting on you").Items.Count.ShouldBe(2);
    }

    [Fact]
    public async Task NothingWaiting_ShowsTheEmptyBellWithNoDot()
    {
        await using var factory = new WebFactory
        {
            SignedInAs = "admin",
            Settings = new Dictionary<string, string> { ["Modules:Samples:UseFakeData"] = "false" },
        };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.ShouldContain("Nothing is waiting on you.");
        html.ShouldContain("aria-label=\"Notifications, nothing waiting\"");
        html.ShouldNotContain("bell-dot");
        html.ShouldNotContain("class=\"dot\"");
    }
}
