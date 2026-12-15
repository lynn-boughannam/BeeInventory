using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// Developer pages (UI Kit, sign-in setup). Outside Development they do not exist (404).
/// In Development they open without sign-in on the developer's own machine (localhost); from any other
/// machine, such as the shared Dev server, the user must be signed in unless <see cref="AllowAnyone"/> is set.
/// Combine with [AllowAnonymous] so the global sign-in requirement does not apply first.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class DevelopmentOnlyAttribute : Attribute, IAuthorizationFilter
{
    /// <summary>Open to anyone in Development, signed in or not (the sign-in setup page).</summary>
    public bool AllowAnyone { get; init; }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var http = context.HttpContext;
        if (!http.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
        {
            context.Result = new NotFoundResult();
            return;
        }

        if (AllowAnyone || http.User.Identity?.IsAuthenticated == true || IsLocal(http))
        {
            return;
        }

        context.Result = new ChallengeResult();
    }

    /// <summary>The request comes from this machine (the developer's own browser).</summary>
    public static bool IsLocal(HttpContext http) =>
        http.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);
}
