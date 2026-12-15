using System.Security.Claims;
using Beesline.BeeSample.SharedKernel.Security;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// Invented people a developer can sign in as on their own machine while Entra ID isn't set up
/// (<see cref="EnvironmentInfo.UsesTestSignIn"/>). They carry the same claims Entra ID sends: name, object ID, app roles.
/// </summary>
public static class TestUsers
{
    public static readonly IReadOnlyList<TestUser> All =
    [
        new("admin", "Nadia Ferro", "Admin", "00000000-0000-0000-0000-00000000a001", [AppRoles.User, AppRoles.Admin]),
        new("formulator", "Rina Takeda", "Formulator", "00000000-0000-0000-0000-00000000f001", [AppRoles.User, AppRoles.Formulator]),
    ];

    public static TestUser? Find(string? key) =>
        All.FirstOrDefault(u => string.Equals(u.Key, key, StringComparison.OrdinalIgnoreCase));
}

public sealed record TestUser(string Key, string Name, string RoleName, string ObjectId, IReadOnlyList<string> Roles)
{
    public ClaimsPrincipal ToPrincipal()
    {
        var claims = new List<Claim>
        {
            new("name", Name),
            new("oid", ObjectId),
            new(ClaimTypes.NameIdentifier, ObjectId),
        };
        claims.AddRange(Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme, "name", ClaimTypes.Role));
    }
}
