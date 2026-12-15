using System.Net;

namespace Beesline.BeeSample.Web.Tests;

/// <summary>Test-user sign-in: only in Development, only without Entra ID, only from this machine.</summary>
public sealed class DevSignInTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SignIn_AsAdminOnLocalhost_OpensTheIngredientList()
    {
        await using var factory = new WebFactory { EntraConfigured = false };
        using var client = factory.CreateNonRedirectingClient();
        var page = await client.GetStringAsync("/Dev/SignIn?ReturnUrl=%2FIngredients%2FIngredients", Ct);
        page.ShouldContain("Nadia Ferro · Admin");

        using var signIn = await client.PostAsync("/Dev/SignIn", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["user"] = "admin",
            ["returnUrl"] = "/Ingredients/Ingredients",
            ["__RequestVerificationToken"] = WebFactory.AntiforgeryToken(page),
        }), Ct);

        signIn.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        signIn.Headers.Location!.OriginalString.ShouldBe("/Ingredients/Ingredients");
        var list = await client.GetStringAsync("/Ingredients/Ingredients", Ct);
        list.ShouldContain("Add ingredient");
        list.ShouldContain("Nadia Ferro");
    }

    [Fact]
    public async Task SignIn_AsFormulatorOpeningAddIngredient_ShowsNoAccessPage()
    {
        await using var factory = new WebFactory { EntraConfigured = false };
        using var client = factory.CreateClient();
        var page = await client.GetStringAsync("/Dev/SignIn", Ct);
        using var signIn = await client.PostAsync("/Dev/SignIn", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["user"] = "formulator",
            ["__RequestVerificationToken"] = WebFactory.AntiforgeryToken(page),
        }), Ct);

        using var response = await client.GetAsync("/Ingredients/Ingredients/Create", Ct);
        var html = await response.Content.ReadAsStringAsync(Ct);

        response.RequestMessage!.RequestUri!.AbsolutePath.ShouldBe("/Error/403");
        html.ShouldContain("have access to this page");
    }

    [Fact]
    public async Task SignInPage_FromAnotherMachine_OffersNoTestUsers()
    {
        await using var factory = new WebFactory { EntraConfigured = false, RemoteIp = IPAddress.Parse("10.0.0.7") };
        using var client = factory.CreateNonRedirectingClient();

        var page = await client.GetStringAsync("/Dev/SignIn", Ct);

        page.ShouldContain("dotnet user-secrets set \"AzureAd:ClientId\"");
        page.ShouldNotContain("Nadia Ferro");
    }

    [Fact]
    public async Task SignInPage_EntraConfigured_OffersNoTestUsers()
    {
        await using var factory = new WebFactory();
        using var client = factory.CreateNonRedirectingClient();

        var page = await client.GetStringAsync("/Dev/SignIn", Ct);

        page.ShouldNotContain("Nadia Ferro");
    }

    [Fact]
    public void Startup_StagingWithFakeData_Fails()
    {
        using var factory = new WebFactory { EnvironmentName = "Staging" }
            .WithWebHostBuilder(builder => builder.UseSetting("Modules:Ingredients:UseFakeData", "true"));

        var error = Should.Throw<InvalidOperationException>(() => factory.CreateClient());

        error.Message.ShouldContain("Invented data is allowed in Development only");
    }
}
