using System.Net;
using Beesline.BeeSample.Web.Infrastructure;

namespace Beesline.BeeSample.IntegrationTests;

public sealed class HealthEndpointTests(BeeSampleWebFactory factory) : IClassFixture<BeeSampleWebFactory>
{
    [Fact]
    public async Task Health_WithLocalDatabase_ReturnsHealthy()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health", ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, $"Body: {body}");
        body.ShouldBe("Healthy");
    }

    [Fact]
    public async Task ErrorPage_WhenAnonymous_ShowsCorrelationIdFromResponseHeader()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/Error/404", ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.ShouldContain("Page not found");
        response.Headers.TryGetValues(CorrelationIdMiddleware.HeaderName, out var values).ShouldBeTrue();
        var correlationId = values!.Single();
        correlationId.ShouldNotBeNullOrWhiteSpace();
        body.ShouldContain(correlationId);
    }
}
