using Beesline.BeeSample.Ingredients;
using Beesline.BeeSample.MasterData;
using Beesline.BeeSample.SharedKernel;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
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
    builder.Services
        .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));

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

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, CurrentUser>();
    builder.Services.AddSingleton<EnvironmentInfo>();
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
