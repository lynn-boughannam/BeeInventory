using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.SharedKernel.Persistence;
using Beesline.BeeSample.SharedKernel.Security;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace Beesline.BeeSample.Ingredients.Tests;

public class IngredientsModuleTests
{
    [Fact]
    public void AddIngredientsModule_UseFakeDataOn_RegistersFakeServiceAndPolicies()
    {
        var services = new ServiceCollection();

        services.AddIngredientsModule(new StubConfiguration(new() { [IngredientsModule.UseFakeDataKey] = "true" }));

        services.ShouldContain(d => d.ServiceType == typeof(IIngredientService) && d.ImplementationType == typeof(FakeIngredientService));
        services.Count(d => d.ServiceType == typeof(PolicyDefinition)).ShouldBe(2);
    }

    [Fact]
    public void AddIngredientsModule_UseFakeDataOff_RegistersDatabaseServiceAndValidators()
    {
        var services = new ServiceCollection();

        services.AddIngredientsModule(new StubConfiguration([]));

        services.ShouldContain(d => d.ServiceType == typeof(IIngredientService) && d.ImplementationType == typeof(IngredientService));
        services.ShouldNotContain(d => d.ImplementationType == typeof(FakeIngredientService));
        services.ShouldContain(d => d.ServiceType == typeof(IValidator<CreateIngredientCommand>));
        services.ShouldContain(d => d.ServiceType == typeof(IValidator<UpdateIngredientCommand>));
        services.ShouldContain(d => d.ServiceType == typeof(IDevSampleData));
    }

    [Fact]
    public void AddIngredientsModule_NullConfiguration_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentNullException>(() => services.AddIngredientsModule(null!));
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
