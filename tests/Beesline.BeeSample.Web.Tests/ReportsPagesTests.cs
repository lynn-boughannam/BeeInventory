using System.Net;
using Beesline.BeeSample.Web.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>The Expiry report on invented data (Stage A): figures, charts, filters, validation and permissions.</summary>
public sealed class ReportsPagesTests
{
    private const string Page = "/Samples/Reports/Expiry";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Expiry_Admin_ShowsTheFiguresChartsAndFindings()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync(Page, Ct);

        html.ShouldContain("<h1>Expired samples</h1>");
        html.ShouldContain(Kpi("Samples in scope", "15"));
        html.ShouldContain(Kpi("Expired", "1", "is-danger"));
        html.ShouldContain("6.7% of samples in scope");
        html.ShouldContain(Kpi("Expiring within 90 days", "3", "is-warning"));
        html.ShouldContain("<span class=\"val\">1 (100.0%)</span>");
        html.ShouldContain("Essential Oils");
        html.ShouldContain("No samples in scope were received before the split year.");
        html.ShouldContain("<strong>Most expired:</strong> Natural holds 1 of the 1 expired sample.");
        html.ShouldContain("value=\"2026\"");
    }

    [Fact]
    public async Task Index_GoesToLibraryStatus()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync("/Samples/Reports", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldBe("/Samples/Reports/Library");
    }

    [Fact]
    public async Task Library_Admin_ShowsFiguresChartsAndFindings()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/Samples/Reports/Library", Ct);

        html.ShouldContain("<h1>Library status</h1>");
        html.ShouldContain(Kpi("Active samples", "16"));
        html.ShouldContain("Not counting 2 discarded");
        html.ShouldContain(Kpi("Available", "13"));
        html.ShouldContain(Kpi("Zero stock", "3", "is-danger"));
        html.ShouldContain(Kpi("Used by formulators", "6"));
        html.ShouldContain("<span class=\"val\">6 (37.5%)</span>");
        html.ShouldContain("<strong>Top category:</strong> Fragrance, with 6 of the 16 active samples.");
        html.ShouldContain("<a class=\"nav-link active\" aria-current=\"page\" href=\"/Samples/Reports/Library\">Library status</a>");
    }

    [Fact]
    public async Task Category_DefaultsToFragranceWithSubcategoriesAndFindings()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/Samples/Reports/Category", Ct);

        html.ShouldContain("<h1>Fragrance: deep dive</h1>");
        html.ShouldContain(Kpi("Fragrance samples in scope", "6"));
        html.ShouldContain(Kpi("Share of library", "37.5%"));
        html.ShouldContain("6 of 15 received in range");
        html.ShouldContain("<span class=\"lbl\" title=\"Woody\">Woody</span>");
        html.ShouldContain("<span class=\"val\">100%</span>");
        html.ShouldContain("<strong>Never used:</strong> Citrus, Floral, Oriental have never been used.");
        html.ShouldContain("<option selected=\"selected\" value=\"8\">Fragrance</option>");
    }

    [Fact]
    public async Task Category_OtherCategoryAndDates_ShowTheirScope()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/Samples/Reports/Category?Filter.Category=Chemicals&Filter.ReceivedFrom=2026-01-01&Filter.ReceivedTo=2026-12-31", Ct);

        html.ShouldContain("<h1>Chemicals: deep dive</h1>");
        html.ShouldContain(Kpi("Chemicals samples in scope", "3"));
        html.ShouldContain("Unspecified");
    }

    [Fact]
    public async Task Category_EndBeforeStart_ShowsTheReasonAndNoReport()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/Samples/Reports/Category?Filter.ReceivedFrom=2026-08-01&Filter.ReceivedTo=2026-07-01", Ct);

        html.ShouldContain("The end of the reception date range can&#x27;t be before its start.");
        html.ShouldNotContain("Share of library");
    }

    [Theory]
    [InlineData("/Samples/Reports/Library")]
    [InlineData("/Samples/Reports/Category")]
    public async Task Reports_Formulator_IsForbidden(string url)
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(url, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Expiry_ReceptionDates_NarrowTheScope()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Page}?Filter.ReceivedFrom=2026-06-20&Filter.ReceivedTo=2026-07-31", Ct);

        html.ShouldContain(Kpi("Samples in scope", "4"));
        html.ShouldContain("value=\"2026-06-20\"");
    }

    [Fact]
    public async Task Expiry_EndBeforeStart_ShowsTheReasonAndNoReport()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Page}?Filter.ReceivedFrom=2026-08-01&Filter.ReceivedTo=2026-07-01", Ct);

        html.ShouldContain("The end of the reception date range can&#x27;t be before its start.");
        html.ShouldNotContain("Samples in scope");
    }

    [Fact]
    public async Task Expiry_SplitYearOutOfRange_ShowsTheReason()
    {
        await using var factory = new WebFactory { SignedInAs = "admin" };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync($"{Page}?Filter.SplitYear=1990", Ct);

        html.ShouldContain("Enter a year from 2000 to 2100.");
        html.ShouldNotContain("Samples in scope");
    }

    [Fact]
    public async Task Expiry_Formulator_IsForbidden()
    {
        await using var factory = new WebFactory { SignedInAs = "formulator" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync(Page, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("admin", true)]
    [InlineData("formulator", false)]
    public async Task Sidebar_ShowsReportsToTheAdminOnly(string user, bool shown)
    {
        await using var factory = new WebFactory { SignedInAs = user };
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/", Ct);

        html.Contains("href=\"/Samples/Reports\"", StringComparison.Ordinal).ShouldBe(shown);
    }

    [Fact]
    public void BarChart_DrawsBarsRelativeToTheLargestAndDropsUnsafeColours()
    {
        var html = Render(new BarChartTagHelper
        {
            Items = [new BarItem("Chemicals", "4", 4, "#FFE699"), new BarItem("Herbs", "1", 1, "red;x:y")],
        });

        html.ShouldContain("style=\"width:100%;background:#FFE699\"");
        html.ShouldContain("style=\"width:25%\"");
    }

    [Fact]
    public void BarChart_NoItems_ShowsTheEmptyText()
    {
        Render(new BarChartTagHelper { EmptyText = "Nothing has expired." }).ShouldBe("<p class=\"text-muted mb-0\">Nothing has expired.</p>");
    }

    private static string Kpi(string label, string value, string? tone = null) =>
        $"<div class=\"label\">{label}</div><div class=\"value{(tone is null ? string.Empty : " " + tone)}\">{value}</div>";

    private static string Render(TagHelper helper)
    {
        var context = new TagHelperContext([], new Dictionary<object, object>(), "test");
        var output = new TagHelperOutput("bar-chart", [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        helper.Process(context, output);
        using var writer = new StringWriter();
        output.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
        return writer.ToString();
    }
}
