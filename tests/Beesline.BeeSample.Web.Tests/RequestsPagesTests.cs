using System.Net;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>
/// Requests &amp; Checkouts on invented data (Stage A): the list for an Admin and for a formulator, requesting a
/// piece from the Stock tab, giving, rejecting, cancelling and permissions. "formulator" is Rina Takeda.
/// </summary>
public sealed class RequestsPagesTests
{
    private const string Page = "/Samples/Requests";
    private const string Samples = "/Samples/Samples";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Index_Admin_SeesEveryRequestAndThePiecesOut()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(Page, Ct);

        html.ShouldContain("<h1>Requests &amp; Checkouts</h1>");
        html.ShouldContain("Waiting on you · 3");
        html.ShouldContain("Out with formulators · 4");
        html.ShouldContain("Omar Selim");
        html.ShouldContain("overdue");
        html.ShouldContain(">Give<");
        html.ShouldContain(">Reject<");
        html.ShouldContain("Log return");
    }

    [Fact]
    public async Task Index_Formulator_SeesOnlyTheirOwnAndCanCancel()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(Page, Ct);

        html.ShouldContain("Waiting on an Admin · 1");
        html.ShouldContain("Currently with you · 1");
        html.ShouldNotContain("Omar Selim");
        html.ShouldContain(">Cancel<");
        html.ShouldNotContain(">Give<");
        html.ShouldNotContain("Log return");
    }

    [Fact]
    public async Task Sidebar_ShowsRequestsAndCheckouts()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.ShouldContain("Requests &amp; Checkouts");
    }

    [Fact]
    public async Task StockTab_Formulator_CanRequestFreePiecesOnly()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var free = await client.GetStringAsync($"{Samples}/Details/7?tab=stock", Ct);
        var requested = await client.GetStringAsync($"{Samples}/Details/4?tab=stock", Ct);

        free.ShouldContain($"{Page}/Create?sampleId=7&amp;piece=3");
        free.ShouldNotContain("Check out");
        requested.ShouldContain("Already requested");
        requested.ShouldNotContain($"{Page}/Create?sampleId=4&amp;piece=1");
    }

    [Fact]
    public async Task StockTab_Admin_SeesWhoRequestedAPieceAndCannotCheckItOutDirectly()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Samples}/Details/4?tab=stock", Ct);

        html.ShouldContain("Requested by Rina Takeda");
        html.ShouldNotContain($"{Samples}/CheckOut/4?piece=1");
    }

    [Fact]
    public async Task Create_Formulator_RequestsThePieceWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();
        var url = $"{Page}/Create?sampleId=7&piece=3";
        (await client.GetStringAsync(url, Ct)).ShouldContain("SL-0107");

        using var response = await PostFormAsync(
            client, $"{Page}/Create", [new("SampleId", "7"), new("Piece", "3"), new("Purpose", "Invented trial")], url);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldBe(Page);
        var list = await client.GetStringAsync(Page, Ct);
        list.ShouldContain("Piece #3 of SL-0107 requested. An Admin will hand it over.");
        list.ShouldContain("Waiting on an Admin · 2");
    }

    [Fact]
    public async Task Create_Admin_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync($"{Page}/Create?sampleId=7&piece=3", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Give_Admin_ChecksThePieceOutWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{Page}/Give/5", [], Page);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var list = await client.GetStringAsync(Page, Ct);
        list.ShouldContain("Request #5 given: the piece is checked out.");
        list.ShouldContain("Waiting on you · 2");
        list.ShouldContain("Out with formulators · 5");
    }

    [Fact]
    public async Task Give_ExpiredPieceWithoutReason_StaysOnTheListWithTheReason()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{Page}/Give/4", [], Page);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("expired on 23-Nov-2026");
    }

    [Fact]
    public async Task Reject_WithReason_GoesBackWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{Page}/Reject/3", [new("reason", "Invented reason: reserved.")], Page);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var list = await client.GetStringAsync(Page, Ct);
        list.ShouldContain("Request #3 rejected.");
        list.ShouldContain("Invented reason: reserved.");
    }

    [Fact]
    public async Task Give_FormulatorPost_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{Page}/Give/5", [], Page);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cancel_OwnRequest_GoesBackWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{Page}/Cancel/5", [], Page);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var list = await client.GetStringAsync(Page, Ct);
        list.ShouldContain("Request #5 cancelled.");
        list.ShouldContain("Waiting on an Admin · 0");
    }

    [Fact]
    public async Task Cancel_SomeoneElsesRequest_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{Page}/Cancel/3", [], Page);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string url, List<KeyValuePair<string, string>> fields, string tokenPage)
    {
        var page = await client.GetStringAsync(tokenPage, Ct);
        fields.Add(new("__RequestVerificationToken", WebFactory.AntiforgeryToken(page)));
        return await client.PostAsync(url, new FormUrlEncodedContent(fields), Ct);
    }
}
