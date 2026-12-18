using System.Globalization;
using System.Security.Claims;
using Beesline.BeeSample.Samples;
using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.SharedKernel.Time;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.Infrastructure.Notifications;
using Microsoft.AspNetCore.Authorization;

namespace Beesline.BeeSample.Web.Areas.Samples.Notifications;

/// <summary>
/// The Samples module's bell groups (current rules 1 and 2): requests waiting for the Admin, overdue checkouts
/// (the Admin sees everyone's, a formulator only their own) and requests withdrawn in the last week (Admin).
/// </summary>
public sealed class SamplesNotifications(
    IRequestService requests, IAuthorizationService authorization, LinkGenerator links, IClock clock) : INotificationContributor
{
    /// <summary>How long a withdrawn request stays in the bell.</summary>
    public const int CancelledShownDays = 7;

    public async Task<IReadOnlyList<NotificationGroup>> GetAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        if (!(await authorization.AuthorizeAsync(user, SamplesPolicies.View)).Succeeded)
        {
            return [];
        }

        var canManage = (await authorization.AuthorizeAsync(user, SamplesPolicies.Manage)).Succeeded;
        var overview = await requests.GetOverviewAsync(canManage, ct);
        var url = links.GetPathByAction("Index", "Requests", new { area = SamplesMenu.Area }) ?? "/";
        var today = DateOnly.FromDateTime(clock.UtcNow);
        var groups = new List<NotificationGroup>();

        if (canManage)
        {
            groups.Add(new NotificationGroup("Waiting on you", 10, [.. overview.Waiting.Select(r => new NotificationItem(
                $"{r.RequestedBy} asked for {r.SampleCode} #{Number(r.PieceNumber)}",
                $"{r.RmName} · {BeeFormat.Weight(r.RemainingGrams)} g left{(r.PieceExpired ? " · expired" : string.Empty)}",
                "Give", NotificationTone.Action, url))])
            { MenuArea = SamplesMenu.Area, MenuController = "Requests" });
        }

        groups.Add(new NotificationGroup("Checkouts", 20, [.. overview.Out.Where(p => p.IsOverdue).Select(p => new NotificationItem(
            canManage ? $"{p.SampleCode} #{Number(p.PieceNumber)} with {p.HeldBy}" : $"{p.SampleCode} #{Number(p.PieceNumber)} is overdue",
            canManage ? p.RmName : $"{p.RmName} · please return it",
            $"{Number(p.DaysOut)} days", NotificationTone.Late, url))])
        { MenuArea = SamplesMenu.Area, MenuController = "Requests" });

        if (canManage)
        {
            groups.Add(new NotificationGroup("Cancelled requests", 50, [.. overview.Answered
                .Where(r => r.Status == PieceRequestStatus.Cancelled && r.AnsweredOn is { } on && today.DayNumber - on.DayNumber < CancelledShownDays)
                .Select(r => new NotificationItem(
                    $"{r.RequestedBy} withdrew a request",
                    $"{r.SampleCode} #{Number(r.PieceNumber)} · {r.RmName}",
                    Age(today.DayNumber - r.AnsweredOn!.Value.DayNumber), NotificationTone.Info, url))]));
        }

        return groups;
    }

    private static string Age(int days) => days switch
    {
        <= 0 => "Today",
        1 => "Yesterday",
        _ => $"{Number(days)} days ago",
    };

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
