namespace Beesline.BeeSample.SharedKernel.Time;

/// <summary>
/// Current time. Inject it instead of calling <see cref="DateTime.UtcNow"/>, so tests can fix the time.
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
}
