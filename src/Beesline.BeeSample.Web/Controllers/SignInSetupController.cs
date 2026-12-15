using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Controllers;

/// <summary>
/// Shown instead of the Microsoft sign-in when this machine has no Entra ID app registration configured
/// (Development only). On the developer's own machine it offers test users to sign in as; from anywhere
/// else it only explains how to add the IDs to User Secrets.
/// </summary>
[AllowAnonymous]
[DevelopmentOnly(AllowAnyone = true)]
[Route("Dev/SignIn")]
public sealed class SignInSetupController(EnvironmentInfo environment) : Controller
{
    [HttpGet("")]
    public IActionResult Index(string? returnUrl) =>
        View(new SignInSetupViewModel(TestSignInAllowed, SafeReturnUrl(returnUrl), TestUsers.All));

    [HttpPost("")]
    public async Task<IActionResult> SignInAs(string? user, string? returnUrl)
    {
        if (!TestSignInAllowed || TestUsers.Find(user) is not { } testUser)
        {
            return NotFound();
        }

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, testUser.ToPrincipal());
        return LocalRedirect(SafeReturnUrl(returnUrl));
    }

    [HttpPost("SignOut")]
    public async Task<IActionResult> SignOutTestUser()
    {
        if (!environment.UsesTestSignIn)
        {
            return NotFound();
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Index));
    }

    private bool TestSignInAllowed => environment.UsesTestSignIn && DevelopmentOnlyAttribute.IsLocal(HttpContext);

    private string SafeReturnUrl(string? url) => Url.IsLocalUrl(url) ? url! : "/";
}
