using Beesline.BeeSample.MasterData.Application.ReferenceLists;
using Beesline.BeeSample.MasterData.Infrastructure;
using Beesline.BeeSample.SharedKernel.Persistence;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.MasterData;

public static class MasterDataModule
{
    /// <summary>
    /// Registers everything the MasterData module needs. Called once from Program.cs.
    /// Features are added slice by slice; IMasterDataApi arrives when another module needs it.
    /// </summary>
    public static IServiceCollection AddMasterDataModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddModuleDbContext<MasterDataDbContext>(configuration, MasterDataDbContext.Schema);
        services.AddScoped<IMasterDataDbContext>(provider => provider.GetRequiredService<MasterDataDbContext>());
        services.AddScoped<IDevSampleData, MasterDataSampleData>();

        foreach (var policy in MasterDataPolicies.All)
        {
            services.AddSingleton(policy);
        }

        // Reference Lists (FEATURE_STANDARD §7: a simple list, built functional in one go).
        services.AddScoped<IListEntryService, ListEntryService>();
        services.AddSingleton<IValidator<CreateListEntryCommand>, CreateListEntryCommandValidator>();
        services.AddSingleton<IValidator<UpdateListEntryCommand>, UpdateListEntryCommandValidator>();
        return services;
    }
}
