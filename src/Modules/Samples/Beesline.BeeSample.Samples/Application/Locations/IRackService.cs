namespace Beesline.BeeSample.Samples.Application.Locations;

/// <summary>
/// The only entry point the Locations controller uses (FEATURE_STANDARD §2). Read-only: samples are moved from
/// their own page (location rule 4). Stage A is served by <see cref="FakeRackService"/>.
/// </summary>
public interface IRackService
{
    /// <summary>All 50 cells A1 to J5, the shelf plan's legend, and the stock health of the samples on the rack.</summary>
    Task<RackDto> GetRackAsync(CancellationToken ct);
}
