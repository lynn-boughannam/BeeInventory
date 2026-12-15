using System.Net;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>The Ingredient List screens on invented data (Stage A): list, details, add, edit, deactivate, permissions.</summary>
public sealed class IngredientsPagesTests
{
    private const string List = "/Ingredients/Ingredients";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Index_Admin_ShowsActiveIngredientsAndAddButton()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(List, Ct);

        html.ShouldContain("<h1>Ingredient List</h1>");
        html.ShouldContain("Showing 1–22 of 22 ingredients");
        html.ShouldContain("class=\"bee-row-incomplete\"");
        html.ShouldContain("Add ingredient");
        html.ShouldContain("class=\"bee-navlink active\"");
    }

    [Fact]
    public async Task Index_Formulator_HidesAddButton()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(List, Ct);

        html.ShouldContain("Showing 1–22 of 22 ingredients");
        html.ShouldNotContain("Add ingredient");
    }

    [Fact]
    public async Task Index_IncompleteOnlyFilter_ShowsOnlyIncompleteIngredients()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{List}?IncompleteOnly=true", Ct);

        html.ShouldContain("Showing 1–4 of 4 ingredients");
    }

    [Fact]
    public async Task Index_NotSignedIn_SendsToSignIn()
    {
        await using var factory = new WebFactory { EntraConfigured = false };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(List, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.AbsolutePath.ShouldBe("/Dev/SignIn");
    }

    [Fact]
    public async Task Details_Admin_ShowsRecordTabsAndActions()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{List}/Details/3", Ct);

        html.ShouldContain("<h1>Polyglyceryl-7 Moonate</h1>");
        html.ShouldContain("<li class=\"breadcrumb-item active\" aria-current=\"page\">INCI0003</li>");
        html.ShouldContain("Used in (2)");
        html.ShouldContain("Edit ingredient");
        html.ShouldContain("Deactivate INCI0003?");
        html.ShouldContain("Created by Nadia Ferro on ");
    }

    [Fact]
    public async Task Details_Formulator_ShowsNoEditActions()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{List}/Details/3", Ct);

        html.ShouldContain("<h1>Polyglyceryl-7 Moonate</h1>");
        html.ShouldNotContain("Edit ingredient");
        html.ShouldNotContain("Deactivate");
    }

    [Fact]
    public async Task Details_UnknownId_ReturnsNotFound()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync($"{List}/Details/999", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_AdminPostsNewName_RedirectsToDetailsWithToast()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{List}/Create", new() { ["InciName"] = "Aurora Leaf Wax", ["YukaRating"] = "4" });

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldBe($"{List}/Details/25");
        var details = await client.GetStringAsync(response.Headers.Location.OriginalString, Ct);
        details.ShouldContain("INCI0025");
        details.ShouldContain("Aurora Leaf Wax added to the Ingredient List.");
    }

    [Fact]
    public async Task Create_AdminPostsDuplicateName_ShowsErrorOnTheField()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{List}/Create", new() { ["InciName"] = "polyglyceryl-7 moonate" });
        var html = await response.Content.ReadAsStringAsync(Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("already exists as INCI0003");
        html.ShouldContain("Fix the 1 field marked below");
    }

    [Fact]
    public async Task Edit_AdminSavesChange_RedirectsToDetails()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var form = await client.GetStringAsync($"{List}/Edit/1", Ct);

        using var response = await PostFormAsync(client, $"{List}/Edit/1", new()
        {
            ["InciName"] = "Lunaria Seed Ester",
            ["RowVersion"] = HiddenValue(form, "RowVersion"),
            ["Comments"] = "Checked against the new dossier.",
        });

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var details = await client.GetStringAsync($"{List}/Details/1", Ct);
        details.ShouldContain("Checked against the new dossier.");
    }

    [Fact]
    public async Task Edit_StaleRowVersion_ShowsConflictMessage()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{List}/Edit/1", new() { ["InciName"] = "Lunaria Seed Ester", ["RowVersion"] = "AAAAAAAAAAA=" });
        var html = await response.Content.ReadAsStringAsync(Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("Someone else saved this ingredient after you opened it.");
    }

    [Theory]
    [InlineData("/Create")]
    [InlineData("/Edit/1")]
    public async Task EditPages_Formulator_AreForbidden(string page)
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(List + page, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Deactivate_FormulatorPost_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.PostAsync($"{List}/Deactivate/1", new FormUrlEncodedContent([]), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Deactivate_IngredientInUse_StaysActiveAndSaysWhere()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{List}/Deactivate/3", [], tokenPage: $"{List}/Details/3");
        var html = await response.Content.ReadAsStringAsync(Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("INCI0003 is still used by SL-0103, SL-0104.");
    }

    [Fact]
    public async Task Deactivate_UnusedIngredient_RedirectsWithToastAndMovesToInactive()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{List}/Deactivate/1", [], tokenPage: $"{List}/Details/1");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var inactive = await client.GetStringAsync($"{List}?Status=Inactive", Ct);
        inactive.ShouldContain("Showing 1–3 of 3 ingredients");
    }

    /// <summary>Posts a form with the antiforgery token (and its cookie) taken from <paramref name="tokenPage"/>.</summary>
    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string url, Dictionary<string, string> fields, string? tokenPage = null)
    {
        var page = await client.GetStringAsync(tokenPage ?? url, Ct);
        fields["__RequestVerificationToken"] = WebFactory.AntiforgeryToken(page);
        return await client.PostAsync(url, new FormUrlEncodedContent(fields), Ct);
    }

    private static string HiddenValue(string html, string name)
    {
        var match = System.Text.RegularExpressions.Regex.Match(html, $"name=\"{name}\" value=\"([^\"]*)\"|value=\"([^\"]*)\"[^>]*name=\"{name}\"");
        match.Success.ShouldBeTrue($"The form has no hidden {name}.");
        return WebUtility.HtmlDecode(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value);
    }
}
