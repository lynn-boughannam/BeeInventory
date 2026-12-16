using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.SharedKernel.Results;

namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>
/// The only entry point the Samples controller uses (FEATURE_STANDARD §2). Stage A is served by
/// <see cref="FakeSampleService"/>; Stage B adds the database implementation behind the same interface.
/// </summary>
public interface ISampleService
{
    Task<PagedResult<SampleListItemDto>> ListAsync(SampleListQuery query, CancellationToken ct);

    /// <summary>Fails with NotFound when there is no sample with this ID.</summary>
    Task<Result<SampleDetailsDto>> GetAsync(int id, CancellationToken ct);

    /// <summary>Active entries of the pick lists and the active ingredients the form uses.</summary>
    Task<SampleLookupsDto> GetLookupsAsync(CancellationToken ct);

    /// <summary>Returns the new sample's ID. The code is assigned on save (decision D4, recommended).</summary>
    Task<Result<int>> CreateAsync(CreateSampleCommand command, CancellationToken ct);

    /// <summary>Fails when the sample is discarded (sample rule 5) or someone else saved it first.</summary>
    Task<Result> UpdateAsync(UpdateSampleCommand command, CancellationToken ct);

    /// <summary>
    /// Adds the delivery's pieces, a "Received" history entry and, on the first delivery, the shelf location.
    /// Fails on a discarded sample, pieces that don't add up, a taken shelf place, or a sample changed since the form opened.
    /// </summary>
    Task<Result> ReceiveAsync(ReceiveDeliveryCommand command, CancellationToken ct);

    /// <summary>
    /// The rack cells that can still take a sample, A1 to J5, and the cell the shelf plan suggests for this
    /// sample from its source, category and orientation. Discarded samples don't use a place.
    /// </summary>
    Task<ShelfChoicesDto> GetShelfChoicesAsync(int sampleId, CancellationToken ct);

    /// <summary>
    /// Checks an in-stock piece out to a formulator. Stock doesn't drop until usage is logged (receiving rule 5).
    /// Fails on a piece that isn't in stock, a future date, or an expired piece without a reason.
    /// </summary>
    Task<Result> CheckOutAsync(CheckOutPieceCommand command, CancellationToken ct);

    /// <summary>
    /// Takes a checked-out piece back with the grams used. It goes back in stock, or is depleted when nothing is left.
    /// </summary>
    Task<Result> ReturnAsync(ReturnPieceCommand command, CancellationToken ct);

    /// <summary>Discards in-stock pieces with a reason. Checked-out pieces must be returned first.</summary>
    Task<Result> DiscardPiecesAsync(DiscardPiecesCommand command, CancellationToken ct);

    /// <summary>
    /// Moves a shelved sample to another cell with a reason, recorded in its location history and transactions
    /// (location rule 4). Fails on a discarded or unshelved sample, the same cell, or a full or taken place.
    /// </summary>
    Task<Result> MoveAsync(MoveSampleCommand command, CancellationToken ct);

    /// <summary>The people pieces can be checked out to, by name.</summary>
    Task<IReadOnlyList<string>> GetFormulatorsAsync(CancellationToken ct);

    /// <summary>Needs a reason of 1–500 characters. Fails while pieces are out with a formulator (sample rule 6).</summary>
    Task<Result> DiscardAsync(int id, string reason, CancellationToken ct);

    Task<Result> RestoreAsync(int id, CancellationToken ct);

    /// <summary>Only for a sample nothing has ever happened to (sample rule 7). Otherwise discard it.</summary>
    Task<Result> DeleteAsync(int id, CancellationToken ct);
}
