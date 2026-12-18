using Beesline.BeeSample.Samples.Application.Reports;
using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Application.Dashboard;

/// <summary>
/// Stage A (FEATURE_STANDARD §7): the dashboard worked out from the same in-memory store as the other Samples
/// screens, so it changes as pieces are received, given and returned. All data is invented.
/// </summary>
internal sealed class FakeDashboardService(FakeSampleService.Store store, IRequestService requests) : IDashboardService
{
    /// <summary>How many history entries the dashboard lists.</summary>
    public const int ActivityShown = 8;

    /// <summary>The design lists all nine categories.</summary>
    public const int CategoriesShown = 9;

    public async Task<SamplesDashboardDto> GetAsync(bool everyone, CancellationToken ct)
    {
        var overview = await requests.GetOverviewAsync(everyone, ct);
        var all = store.Snapshot();
        var active = all.Where(s => s.Status == SampleStatus.Active).ToList();

        IReadOnlyList<SampleActivityDto> activity = everyone
            ? [.. all
                .SelectMany(s => s.Transactions.Select((t, i) => (Entry: new SampleActivityDto(
                    t.On, s.Id, s.Code, s.RmName, t.Kind, t.Description, t.LoggedBy), Index: i)))
                .OrderByDescending(a => a.Entry.On)
                .ThenBy(a => a.Index)
                .ThenByDescending(a => a.Entry.SampleId)
                .Take(ActivityShown)
                .Select(a => a.Entry)]
            : [];

        return new SamplesDashboardDto
        {
            Active = active.Count,
            Available = active.Count(s => s.RemainingGrams > 0),
            ZeroStock = active.Count(s => s.RemainingGrams == 0),
            Discarded = all.Count - active.Count,
            PendingRequests = overview.Waiting.Count,
            CheckedOut = overview.Out,
            ByCategory = FakeReportService.Shares(active, s => FakeReportService.CategoryName(s.Category), top: CategoriesShown),
            RecentActivity = activity,
        };
    }
}
