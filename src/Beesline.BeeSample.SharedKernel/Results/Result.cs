namespace Beesline.BeeSample.SharedKernel.Results;

/// <summary>
/// Outcome of a use case with no return value. Application services return it for expected failures.
/// </summary>
public class Result
{
    private static readonly Result _success = new([]);

    protected Result(IReadOnlyList<Error> errors)
    {
        Errors = errors;
    }

    public IReadOnlyList<Error> Errors { get; }

    public bool IsSuccess => Errors.Count == 0;

    public bool IsFailure => !IsSuccess;

    public static Result Success() => _success;

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result([error]);
    }

    public static Result Failure(IEnumerable<Error> errors) => new(ToErrorList(errors));

    protected static IReadOnlyList<Error> ToErrorList(IEnumerable<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var list = errors.ToList();
        if (list.Count == 0)
        {
            throw new ArgumentException("A failed result needs at least one error.", nameof(errors));
        }

        return list;
    }
}
