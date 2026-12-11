namespace Beesline.BeeSample.SharedKernel.Navigation;

/// <summary>
/// Where a record type's Details page lives, so any screen can link to it with &lt;record-link&gt;
/// without building another module's URL by hand (FEATURE_STANDARD §6).
/// </summary>
public sealed record RecordLinkRoute(string RecordType, string Controller, string Action = "Details", string? Area = null);
