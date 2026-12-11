using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Controllers;

/// <summary>
/// Shown instead of the Microsoft sign-in when this machine has no Entra ID app registration configured
/// (Development only). Explains how to add the IDs to User Secrets.
/// </summary>
[AllowAnonymous]
[DevelopmentOnly(AllowAnyone = true)]
[Route("Dev/SignIn")]
public sealed class SignInSetupController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
