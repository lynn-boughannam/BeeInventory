using Beesline.BeeSample.SharedKernel.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Beesline.BeeSample.SharedKernel.Persistence;

/// <summary>How every module registers its DbContext (ARCHITECTURE §5): one database, one schema per module.</summary>
public static class ModuleDbContexts
{
    /// <summary>Name of the connection string (User Secrets locally, environment variables on servers).</summary>
    public const string ConnectionStringName = "BeeSample";

    /// <summary>
    /// SQL Server, the module's own migrations history table inside its schema, and the audit and
    /// read-only-reference interceptors.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services, IConfiguration configuration, string schema)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);

        return services.AddDbContext<TContext>((provider, options) => options
            .UseSqlServer(
                configuration.GetConnectionString(ConnectionStringName),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", schema))
            .AddInterceptors(
                provider.GetRequiredService<AuditSaveChangesInterceptor>(),
                provider.GetRequiredService<ReadOnlyReferenceInterceptor>()));
    }
}
