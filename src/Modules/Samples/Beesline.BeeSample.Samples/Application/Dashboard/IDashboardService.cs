namespace Beesline.BeeSample.Samples.Application.Dashboard;

/// <summary>Figures and lists for the dashboard (business requirements: Dashboard figures).</summary>
public interface IDashboardService
{
    /// <summary>Everyone's requests, pieces out and activity with <paramref name="everyone"/>; otherwise the signed-in user's own.</summary>
    Task<SamplesDashboardDto> GetAsync(bool everyone, CancellationToken ct);
}
