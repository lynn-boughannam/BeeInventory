using System.Security.Claims;

namespace Beesline.BeeSample.Web.Infrastructure.Notifications;

/// <summary>
/// Implemented once per module ({Module}Notifications.cs), next to its menu. Notifications are worked out on each
/// page load from live data; nothing is stored or emailed (business requirements: Expiry, alerts and notifications).
/// </summary>
public interface INotificationContributor
{
    /// <summary>The user's groups. Leave out groups with nothing in them.</summary>
    Task<IReadOnlyList<NotificationGroup>> GetAsync(ClaimsPrincipal user, CancellationToken ct);
}

/// <summary>How a row is marked: something to do, something late, or just for information.</summary>
public enum NotificationTone
{
    Action,
    Late,
    Info,
}

/// <summary>
/// One group in the bell, such as "Waiting on you". The sidebar entry for <see cref="MenuArea"/> and
/// <see cref="MenuController"/> gets a dot while the group has rows.
/// </summary>
public sealed record NotificationGroup(string Title, int Order, IReadOnlyList<NotificationItem> Items)
{
    public string? MenuArea { get; init; }

    public string? MenuController { get; init; }
}

/// <summary>One row: what happened, a detail line, a short note on the right (age, action) and where it leads.</summary>
public sealed record NotificationItem(string Title, string Detail, string Meta, NotificationTone Tone, string Url);
