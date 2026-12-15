using Beesline.BeeSample.SharedKernel.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// /health: can the app open a connection to its database? (ARCHITECTURE §6)
/// The response only says Healthy/Unhealthy; details go to the log.
/// </summary>
public sealed class SqlServerHealthCheck(IConfiguration configuration) : IHealthCheck
{
    public const string ConnectionStringName = ModuleDbContexts.ConnectionStringName;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return HealthCheckResult.Unhealthy(
                $"Connection string '{ConnectionStringName}' is not configured. Locally, set it in User Secrets.");
        }

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            await command.ExecuteScalarAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (SqlException ex)
        {
            return HealthCheckResult.Unhealthy("Cannot reach the database.", ex);
        }
    }
}
