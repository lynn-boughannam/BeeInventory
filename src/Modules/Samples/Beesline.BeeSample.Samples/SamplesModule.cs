using Beesline.BeeSample.Samples.Application.Dashboard;
using Beesline.BeeSample.Samples.Application.Locations;
using Beesline.BeeSample.Samples.Application.Reports;
using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Application.Samples;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.Samples;

public static class SamplesModule
{
    /// <summary>Set to true to serve invented data (Stage A). The Web host refuses it outside Development.</summary>
    public const string UseFakeDataKey = "Modules:Samples:UseFakeData";

    /// <summary>
    /// Registers everything the Samples module needs. Called once from Program.cs.
    /// </summary>
    public static IServiceCollection AddSamplesModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        foreach (var policy in SamplesPolicies.All)
        {
            services.AddSingleton(policy);
        }

        if (bool.TryParse(configuration[UseFakeDataKey], out var useFakeData) && useFakeData)
        {
            services.AddSingleton<FakeSampleService.Store>();
            services.AddScoped<ISampleService, FakeSampleService>();
            services.AddScoped<IRequestService, FakeRequestService>();
            services.AddScoped<IRackService, FakeRackService>();
            services.AddScoped<IReportService, FakeReportService>();
            services.AddScoped<IDashboardService, FakeDashboardService>();
        }
        else
        {
            // Stage A: the database implementation arrives in Stage B (FEATURE_STANDARD §7). Until then the app
            // still starts, but opening a Samples page says why it can't work.
            services.AddScoped<ISampleService>(_ => throw new InvalidOperationException(
                $"The Samples module has only invented data so far. Set {UseFakeDataKey} to true (Development only)."));
            services.AddScoped<IRequestService>(_ => throw new InvalidOperationException(
                $"The Samples module has only invented data so far. Set {UseFakeDataKey} to true (Development only)."));
            services.AddScoped<IRackService>(_ => throw new InvalidOperationException(
                $"The Samples module has only invented data so far. Set {UseFakeDataKey} to true (Development only)."));
            services.AddScoped<IReportService>(_ => throw new InvalidOperationException(
                $"The Samples module has only invented data so far. Set {UseFakeDataKey} to true (Development only)."));
            services.AddScoped<IDashboardService>(_ => throw new InvalidOperationException(
                $"The Samples module has only invented data so far. Set {UseFakeDataKey} to true (Development only)."));
        }

        return services;
    }
}
