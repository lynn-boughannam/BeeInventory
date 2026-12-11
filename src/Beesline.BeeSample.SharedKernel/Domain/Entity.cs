using Beesline.BeeSample.SharedKernel.Auditing;

namespace Beesline.BeeSample.SharedKernel.Domain;

/// <summary>
/// Base class for every entity. Audit fields are filled by <see cref="AuditSaveChangesInterceptor"/>;
/// never set them in code.
/// </summary>
public abstract class Entity : IAuditable
{
    public int Id { get; protected set; }

    public DateTime CreatedAtUtc { get; private set; }

    public string CreatedBy { get; private set; } = string.Empty;

    public DateTime? ModifiedAtUtc { get; private set; }

    public string? ModifiedBy { get; private set; }
}
