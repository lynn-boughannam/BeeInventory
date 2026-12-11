using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.Ingredients;

public static class IngredientsModule
{
    /// <summary>
    /// Registers everything the Ingredients module needs. Called once from Program.cs.
    /// The DbContext, services and IIngredientsApi are added by the reference slice (ROADMAP step 4).
    /// </summary>
    public static IServiceCollection AddIngredientsModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        return services;
    }
}
