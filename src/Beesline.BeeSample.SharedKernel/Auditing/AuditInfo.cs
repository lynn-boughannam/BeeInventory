namespace Beesline.BeeSample.SharedKernel.Auditing;

/// <summary>
/// Audit facts for a Details page (&lt;audit-footer&gt;). The names are display names, already resolved
/// from the stored Entra object IDs by the service that builds the view model.
/// </summary>
public sealed record AuditInfo(string CreatedBy, DateTime CreatedAtUtc, string? ModifiedBy, DateTime? ModifiedAtUtc);
