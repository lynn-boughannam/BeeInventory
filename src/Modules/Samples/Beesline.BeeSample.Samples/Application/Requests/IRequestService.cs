using Beesline.BeeSample.SharedKernel.Results;

namespace Beesline.BeeSample.Samples.Application.Requests;

/// <summary>
/// Requests &amp; Checkouts: formulators ask for a piece; the Admin gives or rejects. Giving checks the piece out
/// to the requester; logging its return (<see cref="Samples.ISampleService.ReturnAsync"/>) closes the request.
/// </summary>
public interface IRequestService
{
    /// <summary>Everyone's requests and checkouts with <paramref name="everyone"/>; otherwise the signed-in user's own.</summary>
    Task<RequestsOverviewDto> GetOverviewAsync(bool everyone, CancellationToken ct);

    /// <summary>Pending requests on the sample's pieces.</summary>
    Task<IReadOnlyList<PendingRequestDto>> GetPendingAsync(int sampleId, CancellationToken ct);

    /// <summary>Returns the request's ID. Fails unless the piece is in stock, the sample active and the piece not already requested.</summary>
    Task<Result<int>> RequestAsync(RequestPieceCommand command, CancellationToken ct);

    /// <summary>Checks the piece out to the requester today. An expired piece needs <paramref name="expiredReason"/> (D5).</summary>
    Task<Result> GiveAsync(int requestId, string? expiredReason, CancellationToken ct);

    /// <summary>Needs a reason; the piece isn't touched.</summary>
    Task<Result> RejectAsync(int requestId, string reason, CancellationToken ct);

    /// <summary>Only the requester can withdraw a pending request.</summary>
    Task<Result> CancelAsync(int requestId, CancellationToken ct);
}
