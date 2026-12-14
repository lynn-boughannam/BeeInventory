using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Beesline.BeeSample.IntegrationTests;

/// <summary>
/// The test database. The connection string comes from the Web project's User Secrets (developers) or the
/// ConnectionStrings__BeeSample environment variable (CI). Only a server on this machine is accepted —
/// LocalDB, or a SQL Server container on localhost — so tests can never touch Dev, Staging or Live.
/// </summary>
internal static class LocalDatabase
{
    private static readonly string[] _allowedServers = ["(localdb)", "localhost", "127.0.0.1"];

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
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<EnvironmentInfo>()
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString(SqlServerHealthCheck.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:BeeSample is not set. Set it to your LocalDB database in the Web project's " +
                "User Secrets (dotnet user-secrets set, run in src/Beesline.BeeSample.Web). See docs/SETUP.md.");
        }

        var dataSource = new SqlConnectionStringBuilder(connectionString).DataSource;
        if (!IsOnThisMachine(dataSource))
        {
            throw new InvalidOperationException(
                $"Integration tests run against a server on this machine only (LocalDB or localhost), but the " +
                $"connection string points at '{dataSource}'.");
        }

        return connectionString;
    }

    private static bool IsOnThisMachine(string dataSource)
    {
        // "localhost,1433" or "tcp:localhost" are fine; "localhostserver" is not.
        var server = dataSource.Replace("tcp:", string.Empty, StringComparison.OrdinalIgnoreCase).Split(',', '\\')[0].Trim();
        return dataSource.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase)
            || _allowedServers.Any(s => string.Equals(s, server, StringComparison.OrdinalIgnoreCase));
    }
}
