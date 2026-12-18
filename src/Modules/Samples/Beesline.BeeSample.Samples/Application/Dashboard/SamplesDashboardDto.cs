using Beesline.BeeSample.Samples.Application.Reports;
using Beesline.BeeSample.Samples.Application.Requests;

namespace Beesline.BeeSample.Samples.Application.Dashboard;

/// <summary>
/// The Samples part of the dashboard. Library figures cover everyone's samples; requests, pieces out and
/// recent activity are the signed-in user's own unless the Admin asked for everyone's.
/// </summary>
public sealed record SamplesDashboardDto
{
    /// <summary>Samples not discarded.</summary>
    public required int Active { get; init; }

    public required int Available { get; init; }

    public required int ZeroStock { get; init; }

    public required int Discarded { get; init; }

    /// <summary>Requests waiting for the Admin to give or reject.</summary>
    public required int PendingRequests { get; init; }

    /// <summary>Pieces out with formulators, longest out first.</summary>
    public required IReadOnlyList<CheckedOutPieceDto> CheckedOut { get; init; }

    /// <summary>Active samples per category, the largest first; the rest grouped as "Other".</summary>
    public required IReadOnlyList<ReportShareDto> ByCategory { get; init; }

    /// <summary>The latest history entries across all samples, newest first. Empty unless everyone's was asked for.</summary>
    public required IReadOnlyList<SampleActivityDto> RecentActivity { get; init; }
}

/// <summary>One history entry of a sample, for the dashboard's recent activity.</summary>
public sealed record SampleActivityDto(
    DateOnly On, int SampleId, string SampleCode, string RmName, string Kind, string Description, string LoggedBy);
