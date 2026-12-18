using System.Text.Encodings.Web;
using System.Text.Unicode;
using Beesline.BeeSample.Ingredients;
using Beesline.BeeSample.MasterData;
using Beesline.BeeSample.Samples;
using Beesline.BeeSample.SharedKernel;
using Beesline.BeeSample.SharedKernel.Navigation;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.Web.Areas.Ingredients;
using Beesline.BeeSample.Web.Areas.Ingredients.Dashboard;
using Beesline.BeeSample.Web.Areas.MasterData;
using Beesline.BeeSample.Web.Areas.Samples;
using Beesline.BeeSample.Web.Areas.Samples.Dashboard;
using Beesline.BeeSample.Web.Areas.Samples.Notifications;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.Infrastructure.Dashboard;
using Beesline.BeeSample.Web.Infrastructure.Navigation;
using Beesline.BeeSample.Web.Infrastructure.Notifications;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Extensions.Options;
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
    if (EnvironmentInfo.IsEntraConfigured(builder.Configuration))
    {
        builder.Services
            .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));
    }
    else if (builder.Environment.IsDevelopment())
    {
        // No Dev app registration on this machine yet: pages that need sign-in send the user to /Dev/SignIn,
        // where the developer signs in as a test user on their own machine (localhost only).
        builder.Services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options => options.LoginPath = "/Dev/SignIn");
    }
    else
    {
        throw new InvalidOperationException(
            "AzureAd:TenantId and AzureAd:ClientId must be configured outside Development.");
    }

    // Signed in but not allowed: show the app's own "no access" page. Microsoft.Identity.Web's default page is a
    // Razor Page, which BeeSample doesn't map, so it would be a 404. Applies to Entra ID and test sign-in alike.
    builder.Services.PostConfigure<CookieAuthenticationOptions>(
        CookieAuthenticationDefaults.AuthenticationScheme,
        options => options.AccessDeniedPath = "/Error/403");

    // Invented data (Stage A prototypes) is for Development only (FEATURE_STANDARD §7).
    if (!builder.Environment.IsDevelopment()
        && builder.Configuration.GetSection("Modules").GetChildren().Any(m => m.GetValue<bool>("UseFakeData")))
    {
        throw new InvalidOperationException(
            $"Modules:*:UseFakeData is on in the {builder.Environment.EnvironmentName} environment. Invented data is allowed in Development only.");
    }

    // Every endpoint requires a signed-in user unless it opts out with [AllowAnonymous].
    // Modules add their own policies as PolicyDefinitions (see ModulePolicies).
    builder.Services.AddAuthorization(options =>
        options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    builder.Services.AddSingleton<IConfigureOptions<AuthorizationOptions>, ModulePolicies>();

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
    builder.Services.AddSingleton<INavigationContributor, SamplesMenu>();
    builder.Services.AddSingleton<INavigationContributor, IngredientsMenu>();
    builder.Services.AddSingleton<INavigationContributor, MasterDataMenu>();
    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddSingleton<INavigationContributor, DevNavigation>();
    }

    // Dashboard widgets and notification-bell groups. Stage A: a module's are shown only while it serves invented
    // data, since it has no other data yet; Stage B registers them always.
    builder.Services.AddScoped<DashboardService>();
    builder.Services.AddScoped<NotificationService>();
    if (builder.Configuration.GetValue<bool>(SamplesModule.UseFakeDataKey))
    {
        builder.Services.AddSingleton<IDashboardContributor, SamplesDashboard>();
        builder.Services.AddScoped<SamplesDashboardData>();
        builder.Services.AddScoped<INotificationContributor, SamplesNotifications>();
    }

    if (builder.Configuration.GetValue<bool>(IngredientsModule.UseFakeDataKey))
    {
        builder.Services.AddSingleton<IDashboardContributor, IngredientsDashboard>();
    }

    builder.Services.AddHealthChecks().AddCheck<SqlServerHealthCheck>("database");

    // Modules: one line each (ARCHITECTURE §3).
    builder.Services.AddSharedKernel();
    builder.Services.AddMasterDataModule(builder.Configuration);
    builder.Services.AddIngredientsModule(builder.Configuration);
    builder.Services.AddSamplesModule(builder.Configuration);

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
