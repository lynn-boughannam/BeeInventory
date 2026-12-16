using System.Net;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>
/// Locations &amp; Stock and Move sample on invented data (Stage A): the rack, a drawer, the legend, moving a
/// sample with a reason, and permissions.
/// </summary>
public sealed class LocationsPagesTests
{
    private const string Page = "/Samples/Locations";
    private const string Samples = "/Samples/Samples";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Index_Formulator_ShowsTheLegendRackAndStockHealth()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(Page, Ct);

        html.ShouldContain("<h1>Locations &amp; Stock</h1>");
        html.ShouldContain("Organic (1–2)");
        html.ShouldContain("Not in the plan (4–5)");
        html.ShouldContain("class=\"bee-rack\"");
        html.ShouldContain($"href=\"{Page}?shelf=G1\"");
        html.ShouldContain("style=\"background:#66CCFF\"");
        html.ShouldContain("1 sample · 1 discarded");
        html.ShouldContain("bee-drawer has-zero");
        html.ShouldContain("Zero stock · <strong>2</strong>");
    }

    [Fact]
    public async Task Index_OneShelf_ListsItsSamplesWithStock()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Page}?shelf=g1", Ct);

        html.ShouldContain("Shelf G1 (Extract)");
        html.ShouldContain("1 of 6 places used");
        html.ShouldContain("SL-0112");
        html.ShouldContain("SL-0101");
        html.ShouldContain(">Discarded<");
        html.ShouldContain("Back to shelves");
        html.ShouldNotContain("class=\"bee-rack\"");
    }

    [Fact]
    public async Task Index_UnknownShelf_ShowsTheRack()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Page}?shelf=Z9", Ct);

        html.ShouldContain("class=\"bee-rack\"");
    }

    [Fact]
    public async Task Sidebar_ShowsLocationsAndStock()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.ShouldContain("Locations &amp; Stock");
    }

    [Fact]
    public async Task Details_MoveButton_OnlyForShelvedSamplesAndTheAdmin()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        (await client.GetStringAsync($"{Samples}/Details/3", Ct)).ShouldContain("Move sample");
        (await client.GetStringAsync($"{Samples}/Details/18", Ct)).ShouldNotContain("Move sample");
    }

    [Fact]
    public async Task Move_Form_SuggestsTheShelfPlanZone()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Samples}/Move/3", Ct);

        html.ShouldContain("now in J4-1");
        html.ShouldContain("<option value=\"F5\">");
        html.ShouldNotContain("<option value=\"J4\"");
        html.ShouldContain("Suggested by the shelf plan: Natural zone (C1–E5).");
        html.ShouldContain("<option selected=\"selected\" value=\"C1\">");
    }

    [Fact]
    public async Task Move_SampleAlreadyInItsZone_SaysSoAndSuggestsNothing()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Samples}/Move/7", Ct);

        html.ShouldContain("now in I2-1");
        html.ShouldNotContain("<option value=\"I2\"");
        html.ShouldContain("It is already in its Fragrance · Fruity zone (I2). Choose any other cell.");
        html.ShouldNotContain("selected=\"selected\"");
    }

    [Fact]
    public async Task Move_ValidForm_GoesToLocationsWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var url = $"{Samples}/Move/3";
        var page = await client.GetStringAsync(url, Ct);
        List<KeyValuePair<string, string>> form =
            [new("ShelfLocation", "F5"), new("Reason", "Invented reason: reorganising."), Hidden(page, "RowVersion")];

        using var response = await PostFormAsync(client, url, form, url);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldBe($"{Samples}/Details/3?tab=locations");
        var details = await client.GetStringAsync(response.Headers.Location.OriginalString, Ct);
        details.ShouldContain("SL-0103 moved to F5.");
        details.ShouldContain("Invented reason: reorganising.");
    }

    [Fact]
    public async Task Move_WithoutReason_StaysOnTheForm()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var url = $"{Samples}/Move/3";
        var page = await client.GetStringAsync(url, Ct);
        List<KeyValuePair<string, string>> form = [new("ShelfLocation", "F5"), new("Reason", string.Empty), Hidden(page, "RowVersion")];

        using var response = await PostFormAsync(client, url, form, url);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("Give a reason for the move.");
    }

    [Fact]
    public async Task Move_Formulator_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync($"{Samples}/Move/3", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("#FFE699", "#FFE699")]
    [InlineData("#abc", "#abc")]
    [InlineData("red", null)]
    [InlineData("#FFE699;background:url(x)", null)]
    [InlineData("#FFE699\" onmouseover=\"x", null)]
    [InlineData(null, null)]
    public void ShelfColour_LetsOnlyHexColoursThrough(string? colour, string? expected) =>
        ShelfColour.Safe(colour).ShouldBe(expected);

    private static KeyValuePair<string, string> Hidden(string page, string name)
    {
        var match = System.Text.RegularExpressions.Regex.Match(page, $"name=\"{name}\" value=\"([^\"]*)\"");
        match.Success.ShouldBeTrue($"The page has no hidden {name}.");
        return new(name, WebUtility.HtmlDecode(match.Groups[1].Value));
    }

    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string url, List<KeyValuePair<string, string>> fields, string tokenPage)
    {
        var page = await client.GetStringAsync(tokenPage, Ct);
        fields.Add(new("__RequestVerificationToken", WebFactory.AntiforgeryToken(page)));
        return await client.PostAsync(url, new FormUrlEncodedContent(fields), Ct);
    }
}
