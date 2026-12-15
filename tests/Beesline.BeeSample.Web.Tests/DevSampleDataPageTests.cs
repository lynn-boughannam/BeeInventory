using System.Net;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>The sample data page is a developer tool: Development only.</summary>
public sealed class DevSampleDataPageTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SampleData_DevelopmentOnLocalhost_ShowsTheButton()
    {
        await using var factory = new WebFactory();
        using var client = factory.CreateNonRedirectingClient();

        var html = await client.GetStringAsync("/Dev/SampleData", Ct);

        html.ShouldContain("<h1>Sample data</h1>");
        html.ShouldContain("Add sample data");
    }

    [Fact]
    public async Task SampleData_Production_DoesNotExist()
    {
        await using var factory = new WebFactory { EnvironmentName = "Production" };
        using var client = factory.CreateNonRedirectingClient();

        using var response = await client.GetAsync("/Dev/SampleData", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
