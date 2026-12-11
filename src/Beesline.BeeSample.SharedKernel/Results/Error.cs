namespace Beesline.BeeSample.SharedKernel.Results;

/// <summary>
/// An expected failure. <see cref="Message"/> is shown to the user and must say what to do next.
/// <see cref="Field"/> names the input it belongs to, if any, so the controller can put it in ModelState.
/// </summary>
public sealed record Error(string Code, string Message, ErrorType Type, string? Field = null)
{
    public static Error Validation(string code, string message, string? field = null) =>
        new(code, message, ErrorType.Validation, field);

    public static Error NotFound(string code, string message) =>
        new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) =>
        new(code, message, ErrorType.Conflict);

    public static Error Forbidden(string code, string message) =>
        new(code, message, ErrorType.Forbidden);
}
