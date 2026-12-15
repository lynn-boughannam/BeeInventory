namespace Beesline.BeeSample.SharedKernel.Persistence;

/// <summary>
/// Invented data a module can add to a developer's own empty local database, from the Development-only
/// /Dev/SampleData page. Never part of a migration, so it can't reach Dev, Staging or Live.
/// </summary>
public interface IDevSampleData
{
    /// <summary>Runs in ascending order; master data owners first (ARCHITECTURE §5).</summary>
    int Order { get; }

    /// <summary>Adds the data if the module's tables are empty. Returns what happened, for the developer.</summary>
    Task<string> AddAsync(CancellationToken ct);
}
