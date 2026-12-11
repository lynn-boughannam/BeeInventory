namespace Beesline.BeeSample.SharedKernel.Auditing;

/// <summary>
/// Audit fields stored on every entity. Dates are UTC; users are Entra ID object IDs (oid).
/// </summary>
public interface IAuditable
{
    DateTime CreatedAtUtc { get; }

    string CreatedBy { get; }

    DateTime? ModifiedAtUtc { get; }

    string? ModifiedBy { get; }
}
