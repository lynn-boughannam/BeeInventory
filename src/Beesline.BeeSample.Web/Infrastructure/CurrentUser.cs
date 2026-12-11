using System.Security.Claims;
using Beesline.BeeSample.SharedKernel.Security;
using Microsoft.Identity.Web;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// <see cref="ICurrentUser"/> read from the Entra ID sign-in claims.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? UserId => IsAuthenticated ? Principal!.GetObjectId() : null;

    public string? DisplayName => IsAuthenticated
        ? Principal!.FindFirst("name")?.Value ?? Principal.Identity?.Name
        : null;
}
