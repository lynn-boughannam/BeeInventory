using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

namespace Beesline.BeeSample.Ingredients.Tests;

// Smoke test for the empty module shell. Real feature tests arrive with the reference slice
// in Ingredients/ (FEATURE_STANDARD §2: {Entity}Tests, {Entity}ServiceTests, validator tests).
public class IngredientsModuleTests
{
    [Fact]
    public void AddIngredientsModule_WithConfiguration_ReturnsSameServiceCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddIngredientsModule(new EmptyConfiguration());

        result.ShouldBeSameAs(services);
    }

    [Fact]
    public void AddIngredientsModule_NullConfiguration_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentNullException>(() => services.AddIngredientsModule(null!));
    }

    private sealed class EmptyConfiguration : IConfiguration
    {
        public string? this[string key]
        {
            get => null;
            set { }
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];

        public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);

        public IConfigurationSection GetSection(string key) =>
            throw new NotSupportedException("The module shell reads no configuration yet.");
    }
}
