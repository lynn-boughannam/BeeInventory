namespace Beesline.BeeSample.Web.Models;

public sealed record ErrorViewModel(string CorrelationId, int StatusCode)
{
    public string Title => StatusCode switch
    {
        StatusCodes.Status404NotFound => "Page not found",
        StatusCodes.Status403Forbidden => "You don't have access to this page",
        _ => "Something went wrong",
    };

    public string Message => StatusCode switch
    {
        StatusCodes.Status404NotFound => "Check the address, or go back to the dashboard and open the page from the menu.",
        StatusCodes.Status403Forbidden => "Ask your BeeSample administrator for access if you need this page.",
        _ => "Try again in a moment. If it keeps happening, send the reference below to the BeeSample team.",
    };
}
