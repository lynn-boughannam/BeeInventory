using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.Ingredients.Infrastructure;
using Beesline.BeeSample.SharedKernel.Persistence;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.Ingredients;

public static class IngredientsModule
{
    /// <summary>Set to true to serve the prototype's invented data instead of the database. The Web host refuses it outside Development.</summary>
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

        // Registered either way: dotnet ef and the Development sample data page need the database.
        services.AddModuleDbContext<IngredientsDbContext>(configuration, IngredientsDbContext.Schema);
        services.AddScoped<IIngredientsDbContext>(provider => provider.GetRequiredService<IngredientsDbContext>());
        services.AddScoped<IDevSampleData, IngredientsSampleData>();
        services.AddSingleton<IValidator<CreateIngredientCommand>, CreateIngredientCommandValidator>();
        services.AddSingleton<IValidator<UpdateIngredientCommand>, UpdateIngredientCommandValidator>();

        if (bool.TryParse(configuration[UseFakeDataKey], out var useFakeData) && useFakeData)
        {
            services.AddSingleton<FakeIngredientService.Store>();
            services.AddScoped<IIngredientService, FakeIngredientService>();
        }
        else
        {
            services.AddScoped<IIngredientService, IngredientService>();
        }

        return services;
    }
}
