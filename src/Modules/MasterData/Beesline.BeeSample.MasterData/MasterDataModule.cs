using Beesline.BeeSample.MasterData.Infrastructure;
using Beesline.BeeSample.SharedKernel.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.MasterData;

public static class MasterDataModule
{
    /// <summary>
    /// Registers everything the MasterData module needs. Called once from Program.cs.
    /// Features (services, IMasterDataApi) are added slice by slice.
    /// </summary>
    public static IServiceCollection AddMasterDataModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddModuleDbContext<MasterDataDbContext>(configuration, MasterDataDbContext.Schema);
        services.AddScoped<IDevSampleData, MasterDataSampleData>();
        return services;
    }
}
