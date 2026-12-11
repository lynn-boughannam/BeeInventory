namespace Beesline.BeeSample.SharedKernel.Results;

/// <summary>
/// Outcome of a use case that returns a value (usually an ID or a DTO, never an entity).
/// </summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value)
        : base([])
    {
        _value = value;
    }

    private Result(IReadOnlyList<Error> errors)
        : base(errors)
    {
    }

    /// <summary>The value of a successful result. Reading it on a failure is a bug and throws.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot read the value of a failed result. Check IsSuccess first.");

    public static Result<T> Success(T value) => new(value);

    public static new Result<T> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>([error]);
    }

    public static new Result<T> Failure(IEnumerable<Error> errors) => new(ToErrorList(errors));
}
