using Beesline.BeeSample.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Controllers;

/// <summary>
/// Friendly error page for unhandled exceptions and error status codes. Never shows stack traces or SQL.
/// The correlation ID matches the one in the logs.
/// </summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[Route("Error")]
public sealed class ErrorController : Controller
{
    [Route("")]
    [Route("{statusCode:int}")]
    public IActionResult Index(int? statusCode) =>
        View(new ErrorViewModel(HttpContext.TraceIdentifier, statusCode ?? StatusCodes.Status500InternalServerError));
}
