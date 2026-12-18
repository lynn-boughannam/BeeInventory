using System.Net;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>The dashboard on invented data (Stage A): widgets per role, links to filtered lists, and no data.</summary>
public sealed class DashboardPagesTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Admin_SeesFiguresWhoHasWhatActivityAndStock()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.ShouldContain("<h1>Dashboard</h1>");
        html.ShouldContain(Kpi("Active samples", "16"));
        html.ShouldContain(Kpi("Zero stock", "3", "is-danger"));
        html.ShouldContain(Kpi("Discarded samples", "2"));
        html.ShouldContain(Kpi("Sample requests", "3"));
        html.ShouldContain("<div class=\"label\">Checked out</div>");
        html.ShouldContain(Kpi("Incomplete ingredients", "4", "is-warning"));
        html.ShouldContain("href=\"/Samples/Samples?ZeroStockOnly=true\"");
        html.ShouldContain("href=\"/Samples/Samples?Status=Discarded\"");
        html.ShouldContain("href=\"/Samples/Requests\"");
        html.ShouldContain("href=\"/Ingredients/Ingredients?IncompleteOnly=true\"");
        html.ShouldContain("Who has what");
        html.ShouldContain("Joel Marsh");
        html.ShouldContain("Recent activity");
        html.ShouldContain("Stock health");
        html.ShouldContain("Samples by category");
    }

    [Fact]
    public async Task Formulator_SeesOnlyTheirOwnRequestsAndPieces()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.ShouldContain(Kpi("Active samples", "16"));
        html.ShouldContain(Kpi("My requests", "1"));
        html.ShouldContain("<div class=\"label\">Pieces I have</div>");
        html.ShouldContain("Pieces you have");
        html.ShouldContain("SL-0102");
        html.ShouldNotContain("Joel Marsh");
        html.ShouldNotContain("Discarded samples");
        html.ShouldNotContain("Recent activity");
        html.ShouldNotContain("Incomplete ingredients");
    }

    [Fact]
    public async Task ModulesWithoutData_LeaveAnEmptyDashboardInsteadOfAnError()
    {
        await using var factory = new WebFactory
        {
            SignedInAs = "admin",
            Settings = new Dictionary<string, string>
            {
                ["Modules:Samples:UseFakeData"] = "false",
                ["Modules:Ingredients:UseFakeData"] = "false",
            },
        };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync("/", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("Nothing to show yet.");
    }

    private static string Kpi(string label, string value, string? tone = null) =>
        $"<div class=\"label\">{label}</div><div class=\"value{(tone is null ? string.Empty : " " + tone)}\">{value}</div>";
}
