namespace Beesline.BeeSample.SharedKernel.Persistence;

/// <summary>
/// Marks a module's read-only mapping of another module's core master data table (an <c>*Ref</c> class,
/// ARCHITECTURE §5). <see cref="ReadOnlyReferenceInterceptor"/> refuses to save any change to it.
/// </summary>
public interface IReadOnlyReference;
