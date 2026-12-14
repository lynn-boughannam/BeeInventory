using System.Text.Encodings.Web;
using System.Text.Unicode;
using Beesline.BeeSample.Ingredients;
using Beesline.BeeSample.MasterData;
using Beesline.BeeSample.SharedKernel;
using Beesline.BeeSample.SharedKernel.Navigation;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.Infrastructure.Navigation;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Extensions.WebEncoders;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using Serilog;

// Startup logger, so a failure before the host is built is still logged. Replaced by AddSerilog below.
Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddSerilog((services, logger) => logger
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // Sign-in with Microsoft Entra ID (ARCHITECTURE §7). Tenant and client IDs come from configuration;
    // no client secret is needed for sign-in, and none is ever stored in a file.
    var entraConfigured = !string.IsNullOrWhiteSpace(builder.Configuration["AzureAd:TenantId"])
        && !string.IsNullOrWhiteSpace(builder.Configuration["AzureAd:ClientId"]);
    if (entraConfigured)
    {
        builder.Services
            .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));
    }
    else if (builder.Environment.IsDevelopment())
    {
        // No Dev app registration on this machine yet: pages that need sign-in send the user to a page
        // explaining how to configure it. Nobody can sign in this way.
        builder.Services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options => options.LoginPath = "/Dev/SignIn");
    }
    else
    {
        throw new InvalidOperationException(
            "AzureAd:TenantId and AzureAd:ClientId must be configured outside Development.");
    }

    // Every endpoint requires a signed-in user unless it opts out with [AllowAnonymous].
    builder.Services.AddAuthorization(options =>
        options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

    builder.Services
        .AddControllersWithViews(options =>
        {
            options.Filters.Add(new AuthorizeFilter());
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        })
        .AddMicrosoftIdentityUI();

    // Render non-ASCII text (dashes, accents, Arabic names) as is, instead of as numeric HTML entities.
    builder.Services.Configure<WebEncoderOptions>(options =>
        options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, CurrentUser>();
    builder.Services.AddSingleton<EnvironmentInfo>();

    // Sidebar, breadcrumbs and record links. Modules register their own INavigationContributor.
    builder.Services.AddScoped<NavigationService>();
    builder.Services.AddSingleton<INavigationContributor, CoreNavigation>();
    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddSingleton<INavigationContributor, DevNavigation>();
    }
    builder.Services.AddHealthChecks().AddCheck<SqlServerHealthCheck>("database");

    // Modules: one line each (ARCHITECTURE §3).
    builder.Services.AddSharedKernel();
    builder.Services.AddMasterDataModule(builder.Configuration);
    builder.Services.AddIngredientsModule(builder.Configuration);

    var app = builder.Build();

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseExceptionHandler("/Error");
    app.UseStatusCodePagesWithReExecute("/Error/{0}");
    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    // One fixed culture, so numbers bind with "." decimals whatever the server's Windows settings are.
    // Display formats (dd-MMM-yyyy, 2-decimal weights) are set explicitly in BeeFormat.
    app.UseRequestLocalization(options => options
        .SetDefaultCulture("en-GB")
        .AddSupportedCultures("en-GB")
        .AddSupportedUICultures("en-GB"));
    app.UseSerilogRequestLogging();
    app.UseStaticFiles();
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHealthChecks("/health").AllowAnonymous();
    app.MapControllerRoute("areas", "{area:exists}/{controller=Home}/{action=Index}/{id?}");
    app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "BeeSample stopped unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
