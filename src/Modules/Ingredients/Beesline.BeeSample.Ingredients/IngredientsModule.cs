using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.Ingredients;

public static class IngredientsModule
{
    /// <summary>Set to true to serve invented data (Stage A). The Web host refuses it outside Development.</summary>
    public const string UseFakeDataKey = "Modules:Ingredients:UseFakeData";

    /// <summary>
    /// Registers everything the Ingredients module needs. Called once from Program.cs.
    /// </summary>
    public static IServiceCollection AddIngredientsModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        foreach (var policy in IngredientsPolicies.All)
        {
            services.AddSingleton(policy);
        }

        if (bool.TryParse(configuration[UseFakeDataKey], out var useFakeData) && useFakeData)
        {
            services.AddSingleton<FakeIngredientService.Store>();
            services.AddScoped<IIngredientService, FakeIngredientService>();
        }
        else
        {
            // Stage A: the database implementation arrives in Stage B (FEATURE_STANDARD §7). Until then the app
            // still starts, but opening an Ingredients page says why it can't work.
            services.AddScoped<IIngredientService>(_ => throw new InvalidOperationException(
                $"The Ingredients module has only invented data so far. Set {UseFakeDataKey} to true (Development only)."));
        }

        return services;
    }
}
