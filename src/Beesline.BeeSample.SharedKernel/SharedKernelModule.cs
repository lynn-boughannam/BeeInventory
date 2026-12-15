using Beesline.BeeSample.SharedKernel.Auditing;
using Beesline.BeeSample.SharedKernel.Persistence;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.SharedKernel;

public static class SharedKernelModule
{
    /// <summary>
    /// Registers the shared services. The host registers <c>ICurrentUser</c> itself.
    /// </summary>
    public static IServiceCollection AddSharedKernel(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<AuditSaveChangesInterceptor>();
        services.AddSingleton<ReadOnlyReferenceInterceptor>();
        return services;
    }
}
