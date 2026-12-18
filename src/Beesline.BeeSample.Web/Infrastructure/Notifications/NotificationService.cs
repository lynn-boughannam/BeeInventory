using System.Security.Claims;

namespace Beesline.BeeSample.Web.Infrastructure.Notifications;

/// <summary>
/// The signed-in user's notifications from every module's <see cref="INotificationContributor"/>, worked out once
/// per page for the bell and the sidebar dots.
/// </summary>
public sealed class NotificationService(IEnumerable<INotificationContributor> contributors)
{
    private Task<Notifications>? _notifications;

    public Task<Notifications> GetAsync(ClaimsPrincipal user, CancellationToken ct) => _notifications ??= LoadAsync(user, ct);

    private async Task<Notifications> LoadAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        var groups = new List<NotificationGroup>();
        if (user.Identity?.IsAuthenticated == true)
        {
            foreach (var contributor in contributors)
            {
                groups.AddRange((await contributor.GetAsync(user, ct)).Where(g => g.Items.Count > 0));
            }
        }

        return new Notifications([.. groups.OrderBy(g => g.Order).ThenBy(g => g.Title, StringComparer.Ordinal)]);
    }
}

/// <summary>The bell's groups, in display order.</summary>
public sealed record Notifications(IReadOnlyList<NotificationGroup> Groups)
{
    public int Count => Groups.Sum(g => g.Items.Count);

    /// <summary>True when the sidebar entry for this area and controller has something waiting.</summary>
    public bool HasDot(string? area, string controller) => Groups.Any(g =>
        g.MenuController is not null
        && string.Equals(g.MenuController, controller, StringComparison.OrdinalIgnoreCase)
        && string.Equals(g.MenuArea ?? string.Empty, area ?? string.Empty, StringComparison.OrdinalIgnoreCase));
}
