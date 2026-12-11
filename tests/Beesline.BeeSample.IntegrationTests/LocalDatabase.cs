using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Beesline.BeeSample.IntegrationTests;

/// <summary>
/// The local test database. Reads the connection string from the Web project's User Secrets and
/// refuses anything that is not LocalDB, so tests can never touch Dev, Staging or Live.
/// </summary>
internal static class LocalDatabase
{
    public static string ConnectionString { get; } = LoadConnectionString();

    /// <summary>Same server, a throwaway database name (created and dropped by the test).</summary>
    public static string ForTemporaryDatabase(string prefix)
    {
        var builder = new SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = $"{prefix}_{Guid.NewGuid():N}",
        };
        return builder.ConnectionString;
    }

    private static string LoadConnectionString()
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets<EnvironmentInfo>().Build();
        var connectionString = configuration.GetConnectionString(SqlServerHealthCheck.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:BeeSample is not set. Set it to your LocalDB database in the Web project's " +
                "User Secrets (dotnet user-secrets set, run in src/Beesline.BeeSample.Web).");
        }

        var dataSource = new SqlConnectionStringBuilder(connectionString).DataSource;
        if (!dataSource.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Integration tests run against LocalDB only, but the connection string points at '{dataSource}'.");
        }

        return connectionString;
    }
}
