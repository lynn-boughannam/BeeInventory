using Serilog.Context;

namespace Beesline.BeeSample.Web.Infrastructure;

/// <summary>
/// Gives every request a correlation ID: added to every log line, returned in a response header,
/// and shown on the error page so a user can quote it to support.
/// Registered first, so the exception handler's log entries carry it too.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";
    public const string LogPropertyName = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var correlationId = context.TraceIdentifier;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty(LogPropertyName, correlationId))
        {
            await next(context);
        }
    }
}
