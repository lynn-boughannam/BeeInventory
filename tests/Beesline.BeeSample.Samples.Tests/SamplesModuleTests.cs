using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace Beesline.BeeSample.Samples.Tests;

public class SamplesModuleTests
{
    [Fact]
    public void AddSamplesModule_UseFakeDataOn_RegistersFakeServiceAndPolicies()
    {
        var services = new ServiceCollection();

        services.AddSamplesModule(new StubConfiguration(new() { [SamplesModule.UseFakeDataKey] = "true" }));

        services.ShouldContain(d => d.ServiceType == typeof(ISampleService) && d.ImplementationType == typeof(FakeSampleService));
        services.ShouldContain(d => d.ServiceType == typeof(Application.Locations.IRackService) && d.ImplementationType == typeof(Application.Locations.FakeRackService));
        services.ShouldContain(d => d.ServiceType == typeof(Application.Reports.IReportService) && d.ImplementationType == typeof(Application.Reports.FakeReportService));
        services.ShouldContain(d => d.ServiceType == typeof(IRequestService) && d.ImplementationType == typeof(FakeRequestService));
        services.Count(d => d.ServiceType == typeof(PolicyDefinition)).ShouldBe(4);
    }

    [Fact]
    public void AddSamplesModule_UseFakeDataOff_ServiceFailsWithExplanationWhenUsed()
    {
        var services = new ServiceCollection();
        services.AddSamplesModule(new StubConfiguration([]));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var error = Should.Throw<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<ISampleService>());

        error.Message.ShouldContain(SamplesModule.UseFakeDataKey);
    }

    [Fact]
    public void AddSamplesModule_NullConfiguration_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentNullException>(() => services.AddSamplesModule(null!));
    }

    private sealed class StubConfiguration(Dictionary<string, string?> values) : IConfiguration
    {
        public string? this[string key]
        {
            get => values.GetValueOrDefault(key);
            set => values[key] = value;
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];

        public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);

        public IConfigurationSection GetSection(string key) =>
            throw new NotSupportedException("The module reads single keys only.");
    }
}
