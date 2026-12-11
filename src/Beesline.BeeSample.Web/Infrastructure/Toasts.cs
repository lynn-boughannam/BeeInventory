using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// Success message shown as a toast on the next page, after a redirect (LOOK_AND_FEEL §3).
/// Errors are not toasts: they stay on the page next to what needs fixing.
/// </summary>
public static class Toasts
{
    public const string Key = "bee.toast";

    public static void Success(this ITempDataDictionary tempData, string message)
    {
        ArgumentNullException.ThrowIfNull(tempData);
        tempData[Key] = message;
    }
}
