using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Infrastructure.Notifications;

/// <summary>The bell in the top bar: a dot when anything is waiting, and the groups in a dropdown.</summary>
public sealed class NotificationBellViewComponent(NotificationService notifications) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync() =>
        View(await notifications.GetAsync(UserClaimsPrincipal, HttpContext.RequestAborted));
}
