using System.Net;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>
/// The Sample Library screens on invented data (Stage A): list, filters, details, add, edit, discard, restore,
/// delete and permissions.
/// </summary>
public sealed class SamplesPagesTests
{
    private const string List = "/Samples/Samples";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Index_Admin_ShowsActiveSamplesNewestFirstAndAddButton()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(List, Ct);

        html.ShouldContain("<h1>Sample Library</h1>");
        html.ShouldContain("Showing 1–16 of 16 samples");
        var page = html[html.IndexOf("<main", StringComparison.Ordinal)..];
        page.IndexOf("SL-0118", StringComparison.Ordinal).ShouldBeLessThan(page.IndexOf("SL-0102", StringComparison.Ordinal));
        html.ShouldContain("Add sample");
        html.ShouldContain("Zero stock");
    }

    [Fact]
    public async Task Index_Formulator_SeesTheLibraryWithoutAddButton()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(List, Ct);

        html.ShouldContain("Showing 1–16 of 16 samples");
        html.ShouldNotContain("Add sample");
    }

    [Fact]
    public async Task Index_DiscardedFilter_ShowsDiscardedSamples()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{List}?Status=Discarded", Ct);

        html.ShouldContain("Showing 1–2 of 2 samples");
        html.ShouldContain("Lotus Water Extract");
    }

    [Fact]
    public async Task Sidebar_SignedIn_ShowsSampleLibrary()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.ShouldContain("Sample Library");
    }

    [Fact]
    public async Task Details_Admin_ShowsTabsAndManageActions()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{List}/Details/7?tab=stock", Ct);

        html.ShouldContain("Velvet Fig Accord");
        html.ShouldContain("INCI ingredients (2)");
        html.ShouldContain("Stock by piece (4)");
        html.ShouldContain("Checked out");
        html.ShouldContain("Edit sample");
        html.ShouldContain("Discard sample");
        html.ShouldNotContain("Delete permanently");
    }

    [Fact]
    public async Task Details_SampleWithoutHistory_OffersDelete()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{List}/Details/18?tab=stock", Ct);

        html.ShouldContain("Delete permanently");
        html.ShouldContain("Nothing received yet.");
    }

    [Fact]
    public async Task Details_Formulator_HasNoManageActions()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{List}/Details/7", Ct);

        html.ShouldContain("Velvet Fig Accord");
        html.ShouldNotContain("Edit sample");
        html.ShouldNotContain("Discard sample");
    }

    [Fact]
    public async Task Details_UnknownId_IsNotFound()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync($"{List}/Details/999", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_Formulator_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync($"{List}/Create", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_ValidForm_GoesToTheNewSampleWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{List}/Create", ValidForm(), $"{List}/Create");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var details = await client.GetStringAsync(response.Headers.Location!.OriginalString, Ct);
        details.ShouldContain("Invented Test Butter added to the Sample Library.");
        details.ShouldContain("SL-0119");
    }

    [Fact]
    public async Task Create_FragranceWithoutOrientation_StaysOnTheFormWithTheReason()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var form = ValidForm();
        form[form.FindIndex(f => f.Key == "Category")] = new("Category", "Fragrance");

        using var response = await PostFormAsync(client, $"{List}/Create", form, $"{List}/Create");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("Choose the fragrance orientation.");
    }

    [Fact]
    public async Task Create_NoIngredients_StaysOnTheForm()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var form = ValidForm();
        form.RemoveAll(f => f.Key == "IngredientIds");

        using var response = await PostFormAsync(client, $"{List}/Create", form, $"{List}/Create");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("Choose at least one INCI ingredient.");
    }

    [Fact]
    public async Task Create_Form_HasASearchableIngredientChecklist()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var form = await client.GetStringAsync($"{List}/Create", Ct);

        form.ShouldContain("type=\"search\"");
        form.ShouldContain("data-bee-filter=\"IngredientIds-list\"");
        form.ShouldContain("name=\"IngredientIds\" type=\"checkbox\"");
        form.ShouldContain("0 selected");
        form.ShouldNotContain("multiple=\"multiple\"");
    }

    [Fact]
    public async Task Create_InvalidPost_KeepsTheTickedIngredients()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var form = ValidForm();
        form[form.FindIndex(f => f.Key == "Category")] = new("Category", "Fragrance");

        using var response = await PostFormAsync(client, $"{List}/Create", form, $"{List}/Create");

        var html = await response.Content.ReadAsStringAsync(Ct);
        html.ShouldContain("2 selected");
        html.ShouldContain("checked=\"checked\" class=\"form-check-input\" id=\"IngredientIds-0\"");
    }

    [Fact]
    public async Task Edit_ExistingSample_TicksItsIngredients()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var form = await client.GetStringAsync($"{List}/Edit/7", Ct);

        form.ShouldContain("checked=\"checked\"");
        form.ShouldNotContain("0 selected");
    }

    [Fact]
    public async Task Details_StockTab_ShowsTheTotalReceivedAndRemaining()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var details = await client.GetStringAsync($"{List}/Details/7?tab=stock", Ct);

        details.ShouldContain("Received in total:");
        details.ShouldContain("Remaining:");
    }

    [Fact]
    public async Task Discard_WithReason_GoesBackToDetailsAsDiscarded()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(
            client, $"{List}/Discard/3", [new("reason", "Invented reason: past expiry.")], $"{List}/Details/3");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var details = await client.GetStringAsync($"{List}/Details/3", Ct);
        details.ShouldContain("SL-0103 discarded.");
        details.ShouldContain("Invented reason: past expiry.");
        details.ShouldContain("Restore");
    }

    [Fact]
    public async Task Discard_PieceCheckedOut_ShowsWhyOnDetails()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{List}/Discard/7", [new("reason", "Invented reason")], $"{List}/Details/7");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("Take the pieces back first");
    }

    [Fact]
    public async Task Receive_FirstDelivery_ShowsTheShelfFieldThenGoesToStockWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var form = await client.GetStringAsync($"{List}/Receive/18", Ct);
        form.ShouldContain("Shelf location");
        form.ShouldContain("<select");
        form.ShouldContain("<optgroup label=\"Letter G");
        form.ShouldContain("<option value=\"G1\">");
        form.ShouldContain("<option selected=\"selected\" value=\"F1\">");
        form.ShouldContain("Suggested by the shelf plan: Organic zone");

        using var response = await PostFormAsync(client, $"{List}/Receive/18", ReceiveForm(form, shelf: "H5"), $"{List}/Receive/18");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldBe($"{List}/Details/18?tab=stock");
        var details = await client.GetStringAsync(response.Headers.Location.OriginalString, Ct);
        details.ShouldContain("100.00 g received for SL-0118 in 3 pieces.");
        details.ShouldContain("33.34");
    }

    [Fact]
    public async Task Receive_ExistingSample_HasNoShelfField()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var form = await client.GetStringAsync($"{List}/Receive/7", Ct);

        form.ShouldContain("Receive delivery");
        form.ShouldContain("data-bee-weight-sum");
        form.ShouldNotContain("name=\"ShelfLocation\"");
    }

    [Fact]
    public async Task Receive_WeightsThatDontAddUp_StaysOnTheFormWithTheReason()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var page = await client.GetStringAsync($"{List}/Receive/7", Ct);
        var form = ReceiveForm(page, shelf: null);
        form.Add(new("PieceWeights", "50\n49.99"));
        form[form.FindIndex(f => f.Key == "PieceCount")] = new("PieceCount", "2");

        using var response = await PostFormAsync(client, $"{List}/Receive/7", form, $"{List}/Receive/7");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("The piece weights add up to 99.99 g, not 100.00 g.");
    }

    [Fact]
    public async Task Receive_Formulator_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync($"{List}/Receive/7", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Delete_SampleWithoutHistory_GoesToTheLibrary()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await PostFormAsync(client, $"{List}/Delete/18", [], $"{List}/Details/18");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldBe(List);
    }

    [Fact]
    public async Task Discard_FormulatorPost_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.PostAsync($"{List}/Discard/3", new FormUrlEncodedContent([]), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static List<KeyValuePair<string, string>> ValidForm() =>
    [
        new("RmName", "Invented Test Butter"),
        new("Category", "Oils"),
        new("Source", "Organic"),
        new("SupplierId", "1"),
        new("FunctionId", "1"),
        new("PhysicalFormId", "1"),
        new("ProjectId", "1"),
        new("HazardClass", "NonHazardous"),
        new("DocumentsAvailable", "true"),
        new("IngredientIds", "1"),
        new("IngredientIds", "2"),
    ];

    [Fact]
    public async Task Details_StockTab_OffersPieceActionsToTheAdmin()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var details = await client.GetStringAsync($"{List}/Details/7?tab=stock", Ct);

        details.ShouldContain($"href=\"{List}/CheckOut/7?piece=3\"");
        details.ShouldContain($"href=\"{List}/Return/7?piece=2\"");
        details.ShouldContain($"href=\"{List}/DiscardPieces/7\"");
        details.ShouldContain("Omar Selim since 30-Aug-2026");
    }

    [Fact]
    public async Task Details_StockTab_HasNoPieceActionsForAFormulator()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        var details = await client.GetStringAsync($"{List}/Details/7?tab=stock", Ct);

        details.ShouldNotContain($"{List}/CheckOut/7");
        details.ShouldNotContain($"{List}/DiscardPieces/7");
    }

    [Fact]
    public async Task CheckOut_ValidForm_GoesToStockWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var url = $"{List}/CheckOut/7?piece=3";
        var page = await client.GetStringAsync(url, Ct);
        List<KeyValuePair<string, string>> form =
            [new("Piece", "3"), new("Formulator", "Rina Takeda"), new("CheckedOutOn", "2026-12-14"), Hidden(page, "RowVersion")];

        using var response = await PostFormAsync(client, $"{List}/CheckOut/7", form, url);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldBe($"{List}/Details/7?tab=stock");
        var details = await client.GetStringAsync(response.Headers.Location.OriginalString, Ct);
        details.ShouldContain("SL-0107: Piece #3 checked out to Rina Takeda.");
        details.ShouldContain("Rina Takeda since 14-Dec-2026");
    }

    [Fact]
    public async Task CheckOut_ExpiredPiece_AsksForAReasonUpFront()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var page = await client.GetStringAsync($"{List}/CheckOut/3?piece=1", Ct);

        page.ShouldContain("Piece #1 expired on 23-Nov-2026. To issue it anyway, give a reason.");
        page.ShouldContain("name=\"ExpiredReason\"");
    }

    [Fact]
    public async Task CheckOut_UnknownPiece_IsNotFound()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync($"{List}/CheckOut/7?piece=99", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CheckOut_Formulator_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync($"{List}/CheckOut/7?piece=3", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Return_ValidForm_GoesToStockWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var url = $"{List}/Return/7?piece=2";
        var page = await client.GetStringAsync(url, Ct);
        page.ShouldContain("data-bee-after-return");
        List<KeyValuePair<string, string>> form =
            [new("Piece", "2"), new("ReturnedOn", "2026-12-14"), new("UsedGrams", "8.4"), Hidden(page, "RowVersion")];

        using var response = await PostFormAsync(client, $"{List}/Return/7", form, url);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var details = await client.GetStringAsync(response.Headers.Location!.OriginalString, Ct);
        details.ShouldContain("SL-0107: Piece #2 returned, 8.40 g used.");
    }

    [Fact]
    public async Task Return_MoreThanThePieceHad_StaysOnTheFormWithTheReason()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var url = $"{List}/Return/7?piece=2";
        var page = await client.GetStringAsync(url, Ct);
        List<KeyValuePair<string, string>> form =
            [new("Piece", "2"), new("ReturnedOn", "2026-12-14"), new("UsedGrams", "50"), Hidden(page, "RowVersion")];

        using var response = await PostFormAsync(client, $"{List}/Return/7", form, url);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("Enter the grams used, from 0 up to the 18.40 g piece #2 had left");
    }

    [Fact]
    public async Task DiscardPieces_ChosenPieces_GoesToStockWithAToast()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();
        var url = $"{List}/DiscardPieces/7";
        var page = await client.GetStringAsync(url, Ct);
        page.ShouldContain("data-bee-filter=\"PieceNumbers-list\"");
        page.ShouldNotContain("value=\"2\"");
        List<KeyValuePair<string, string>> form =
            [new("PieceNumbers", "3"), new("PieceNumbers", "4"), new("Reason", "Invented reason: contaminated."), Hidden(page, "RowVersion")];

        using var response = await PostFormAsync(client, url, form, url);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var details = await client.GetStringAsync(response.Headers.Location!.OriginalString, Ct);
        details.ShouldContain("SL-0107: 2 pieces discarded.");
    }

    [Fact]
    public async Task ExpiredPieces_AreMarkedOnTheSampleTheStockTabAndTheLibrary()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var details = await client.GetStringAsync($"{List}/Details/3", Ct);
        var stock = await client.GetStringAsync($"{List}/Details/3?tab=stock", Ct);
        var library = await client.GetStringAsync($"{List}?q=SL-0103", Ct);

        details.ShouldContain("Earliest piece expiry");
        details.ShouldContain("3 pieces expired");
        stock.ShouldContain(">Expired<");
        library.ShouldContain("Earliest expiry");
        library.ShouldContain("3 pieces expired");
    }

    private static KeyValuePair<string, string> Hidden(string page, string name)
    {
        var match = System.Text.RegularExpressions.Regex.Match(page, $"name=\"{name}\" value=\"([^\"]*)\"");
        match.Success.ShouldBeTrue($"The page has no hidden {name}.");
        return new(name, WebUtility.HtmlDecode(match.Groups[1].Value));
    }

    /// <summary>A 100 g delivery in 3 pieces, with the hidden fields copied from the rendered Receive page.</summary>
    private static List<KeyValuePair<string, string>> ReceiveForm(string page, string? shelf)
    {
        List<KeyValuePair<string, string>> form =
        [
            new("ReceivedOn", "2026-12-14"),
            new("ExpiresOn", "2027-12-31"),
            new("Batch", "B-TEST-1"),
            new("QuantityGrams", "100"),
            new("PieceCount", "3"),
        ];
        foreach (var hidden in new[] { "RowVersion", "Code", "RmName", "NeedsShelfLocation" })
        {
            var match = System.Text.RegularExpressions.Regex.Match(page, $"name=\"{hidden}\" value=\"([^\"]*)\"");
            match.Success.ShouldBeTrue($"The Receive page has no hidden {hidden}.");
            form.Add(new(hidden, WebUtility.HtmlDecode(match.Groups[1].Value)));
        }

        if (shelf is not null)
        {
            form.Add(new("ShelfLocation", shelf));
        }

        return form;
    }

    /// <summary>Posts a form with the antiforgery token (and its cookie) taken from <paramref name="tokenPage"/>.</summary>
    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string url, List<KeyValuePair<string, string>> fields, string tokenPage)
    {
        var page = await client.GetStringAsync(tokenPage, Ct);
        fields.Add(new("__RequestVerificationToken", WebFactory.AntiforgeryToken(page)));
        return await client.PostAsync(url, new FormUrlEncodedContent(fields), Ct);
    }
}
