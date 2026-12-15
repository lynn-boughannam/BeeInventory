using System.Net;
using System.Text.RegularExpressions;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>The UI Kit page renders every shared component, and the grid, form and access rules behave.</summary>
public sealed partial class UiKitPageTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UiKit_DevelopmentOnLocalhost_RendersComponentsWithoutSignIn()
    {
        await using var factory = new WebFactory();
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync("/Dev/UiKit", Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("<h1>UI Kit</h1>");
        html.ShouldContain("<li class=\"breadcrumb-item\">Developer</li>");
        html.ShouldContain("class=\"bee-navlink active\"");
        html.ShouldContain("Showing 1–25 of 48 samples");
        html.ShouldContain("<label class=\"form-label bee-required\" for=\"Form_Code\">Sample code</label>");
        html.ShouldContain("type=\"date\"");
        html.ShouldContain("data-pending-label=\"Saving…\"");
        html.ShouldContain("Created by Nadia Ferro on ");
        html.ShouldContain("data-confirm-reason=\"Reason\"");
    }

    [Fact]
    public async Task UiKit_SortByCodeDescending_ShowsHighestCodeFirstAndKeepsSortInPagerLinks()
    {
        await using var factory = new WebFactory();
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/Dev/UiKit?sort=code&desc=true", Ct);

        FirstCode().Match(html).Groups[1].Value.ShouldBe("SL-0116");
        html.ShouldContain("aria-sort=\"descending\"");
        html.ShouldContain("href=\"/Dev/UiKit?sort=code&amp;desc=true&amp;page=2\"");
    }

    [Fact]
    public async Task UiKit_SearchWithNoMatches_ShowsEmptyState()
    {
        await using var factory = new WebFactory();
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/Dev/UiKit?search=no-such-sample", Ct);

        html.ShouldContain("<tr class=\"bee-empty\">");
        html.ShouldContain("0 samples");
    }

    [Fact]
    public async Task UiKit_PostCodeAlreadyUsed_ShowsServerErrorOnTheField()
    {
        await using var factory = new WebFactory();
        using var client = factory.CreateNonRedirectingClient();
        var token = WebFactory.AntiforgeryToken(await client.GetStringAsync("/Dev/UiKit", Ct));

        using var response = await client.PostAsync("/Dev/UiKit", Form(token, code: "SL-0116"), Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("SL-0116 is already used by Orchid Veil Accord. Enter another code.");
        html.ShouldContain("Fix the 1 field marked below, then save again.");
        html.ShouldContain("input-validation-error");
    }

    [Fact]
    public async Task UiKit_PostValidForm_RedirectsAndShowsToast()
    {
        await using var factory = new WebFactory();
        using var client = factory.CreateClient();
        var token = WebFactory.AntiforgeryToken(await client.GetStringAsync("/Dev/UiKit", Ct));

        using var response = await client.PostAsync("/Dev/UiKit", Form(token, code: "sl-0200"), Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("Sample SL-0200 saved.");
        html.ShouldContain("data-autoshow");
    }

    [Fact]
    public async Task SampleDetail_StockTab_ShowsBreadcrumbAndOnlyThatTab()
    {
        await using var factory = new WebFactory();
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/Dev/UiKit/Samples/116?tab=stock", Ct);

        html.ShouldContain("<a href=\"/Dev/UiKit\">UI Kit</a>");
        html.ShouldContain("<li class=\"breadcrumb-item active\" aria-current=\"page\">SL-0116</li>");
        html.ShouldContain("<a class=\"nav-link active\" aria-current=\"page\" href=\"/Dev/UiKit/Samples/116?tab=stock#detail-section\">Stock</a>");
        html.ShouldContain("Remaining (g)");
        html.ShouldNotContain("Batch / lot");
    }

    [Fact]
    public async Task UiKit_AnonymousFromAnotherMachine_IsSentToSignIn()
    {
        await using var factory = new WebFactory { EntraConfigured = false, RemoteIp = IPAddress.Parse("10.20.30.40") };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync("/Dev/UiKit", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().ShouldStartWith("http://localhost/Dev/SignIn");
    }

    [Fact]
    public async Task UiKit_Production_DoesNotExist()
    {
        await using var factory = new WebFactory { EnvironmentName = "Production" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync("/Dev/UiKit", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Home_DevelopmentWithoutEntraIdsOnLocalhost_SendsToTestUserSignIn()
    {
        await using var factory = new WebFactory { EntraConfigured = false };
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/", Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);

        response.RequestMessage!.RequestUri!.AbsolutePath.ShouldBe("/Dev/SignIn");
        html.ShouldContain("Sign in as a test user");
        html.ShouldContain("Nadia Ferro · Admin");
    }

    [Fact]
    public void Startup_ProductionWithoutEntraIds_Fails()
    {
        using var factory = new WebFactory { EnvironmentName = "Production", EntraConfigured = false };

        var error = Should.Throw<InvalidOperationException>(() => factory.CreateClient());

        error.Message.ShouldContain("AzureAd:TenantId and AzureAd:ClientId must be configured");
    }

    private static FormUrlEncodedContent Form(string token, string code) => new(new Dictionary<string, string>
    {
        ["__RequestVerificationToken"] = token,
        ["Form.Code"] = code,
        ["Form.Category"] = "Fragrance",
        ["Form.ExpiresOn"] = "2027-09-30",
        ["Form.WeightGrams"] = "12.5",
        ["Form.IsHazardous"] = "false",
    });

    [GeneratedRegex("<strong>(SL-\\d{4})</strong>")]
    private static partial Regex FirstCode();
}
