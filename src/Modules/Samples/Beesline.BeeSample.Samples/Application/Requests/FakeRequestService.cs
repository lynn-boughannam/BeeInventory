using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging;
using StoredRequest = Beesline.BeeSample.Samples.Application.Samples.FakeSampleService.StoredRequest;

namespace Beesline.BeeSample.Samples.Application.Requests;

/// <summary>
/// Stage A (FEATURE_STANDARD §7): requests kept in the same in-memory store as the samples, so giving a piece
/// and checking it out are saved together. The requester is the signed-in user's display name; Stage B uses
/// the user ID. All people are invented.
/// </summary>
internal sealed class FakeRequestService(
    FakeSampleService.Store store,
    ICurrentUser currentUser,
    IClock clock,
    ILogger<FakeRequestService> logger) : IRequestService
{
    public const int MaxPurposeLength = 200;

    private const int AnsweredShown = 20;

    private string UserName => currentUser.DisplayName ?? "Unknown user";

    private DateOnly Today => DateOnly.FromDateTime(clock.UtcNow);

    public Task<RequestsOverviewDto> GetOverviewAsync(bool everyone, CancellationToken ct)
    {
        var (samples, requests) = store.SnapshotAll();
        bool Mine(string person) => everyone || string.Equals(person, UserName, StringComparison.OrdinalIgnoreCase);

        var visible = requests.Where(r => Mine(r.RequestedBy)).Select(r => ToDto(r, samples)).OfType<PieceRequestDto>().ToList();
        var waiting = visible.Where(r => r.Status == PieceRequestStatus.Pending).OrderBy(r => r.RequestedOn).ThenBy(r => r.Id).ToList();
        var answered = visible.Where(r => r.Status != PieceRequestStatus.Pending)
            .OrderByDescending(r => r.AnsweredOn ?? r.RequestedOn).ThenByDescending(r => r.Id).Take(AnsweredShown).ToList();
        var outNow = samples
            .Where(s => s.Status == SampleStatus.Active)
            .SelectMany(s => s.Pieces
                .Where(p => p.State == PieceState.CheckedOut && p.HeldBy is not null && Mine(p.HeldBy))
                .Select(p => new CheckedOutPieceDto(
                    s.Id, s.Code, s.RmName, p.Number, p.RemainingGrams, p.HeldBy!, p.HeldSince ?? p.ReceivedOn,
                    Today.DayNumber - (p.HeldSince ?? p.ReceivedOn).DayNumber)))
            .OrderByDescending(p => p.DaysOut).ThenBy(p => p.SampleCode, StringComparer.Ordinal)
            .ToList();
        return Task.FromResult(new RequestsOverviewDto(waiting, outNow, answered));
    }

    public Task<IReadOnlyList<PendingRequestDto>> GetPendingAsync(int sampleId, CancellationToken ct)
    {
        var (_, requests) = store.SnapshotAll();
        IReadOnlyList<PendingRequestDto> pending = [.. requests
            .Where(r => r.SampleId == sampleId && r.Status == PieceRequestStatus.Pending)
            .Select(r => new PendingRequestDto(r.Id, r.PieceNumber, r.RequestedBy))];
        return Task.FromResult(pending);
    }

    public Task<Result<int>> RequestAsync(RequestPieceCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);
        var purpose = string.IsNullOrWhiteSpace(command.Purpose) ? null : command.Purpose.Trim();
        var result = store.Write((samples, requests) =>
        {
            var sample = samples.Find(s => s.Id == command.SampleId);
            if (sample is null)
            {
                return Result<int>.Failure(FakeSampleService.NotFound());
            }

            if (sample.Status == SampleStatus.Discarded)
            {
                return Result<int>.Failure(Error.Conflict("Requests.SampleDiscarded", $"{sample.Code} is discarded, so its pieces can't be requested."));
            }

            if (!FakeSampleService.SeedData.Formulators.Contains(UserName, StringComparer.OrdinalIgnoreCase))
            {
                return Result<int>.Failure(Error.Forbidden("Requests.NotAFormulator", "Only formulators can request pieces."));
            }

            var piece = sample.Pieces.FirstOrDefault(p => p.Number == command.PieceNumber);
            if (piece is null)
            {
                return Result<int>.Failure(Error.NotFound(
                    "Requests.NoSuchPiece", $"{sample.Code} has no piece #{command.PieceNumber}. Go back to the sample and choose a piece."));
            }

            if (piece.State != PieceState.InStock)
            {
                return Result<int>.Failure(FakeSampleService.NotInStock(piece));
            }

            if (FakeSampleService.Requested(requests, sample.Id, piece.Number) is { } pending)
            {
                return Result<int>.Failure(Error.Conflict("Requests.AlreadyRequested", pending.Message.Replace(
                    " Give or reject the request on Requests & Checkouts first.", " Choose another piece, or wait for an answer.", StringComparison.Ordinal)));
            }

            if (purpose?.Length > MaxPurposeLength)
            {
                return Result<int>.Failure(Error.Validation(
                    "Requests.PurposeTooLong", $"Shorten the purpose to {MaxPurposeLength} characters or fewer.", nameof(command.Purpose)));
            }

            var id = requests.Count == 0 ? 1 : requests.Max(r => r.Id) + 1;
            requests.Add(new StoredRequest(id, sample.Id, piece.Number, UserName, Today, purpose, PieceRequestStatus.Pending));
            return Result<int>.Success(id);
        });

        if (result.IsSuccess)
        {
            logger.LogInformation("Request {RequestId} for piece {Piece} of sample {SampleId} raised by {UserId}",
                result.Value, command.PieceNumber, command.SampleId, currentUser.UserId);
        }

        return Task.FromResult(result);
    }

    public Task<Result> GiveAsync(int requestId, string? expiredReason, CancellationToken ct)
    {
        var reason = expiredReason?.Trim();
        var result = Answer(requestId, (request, samples, index) =>
        {
            var sample = samples[index];
            if (sample.Status == SampleStatus.Discarded)
            {
                return FakeSampleService.IsDiscarded(sample);
            }

            var piece = sample.Pieces.First(p => p.Number == request.PieceNumber);
            if (piece.State != PieceState.InStock)
            {
                return Error.Conflict(
                    "Requests.PieceGone",
                    $"{FakeSampleService.NotInStock(piece).Message.Split(". ")[0]}, so it can't be given. Reject the request with a reason.");
            }

            var expired = piece.ExpiresOn < Today;
            if (expired && string.IsNullOrEmpty(reason))
            {
                return Error.Validation(
                    "Requests.PieceExpired",
                    $"Piece #{piece.Number} of {sample.Code} expired on {piece.ExpiresOn:dd-MMM-yyyy}. Give a reason to issue it anyway, or reject the request.");
            }

            if (reason?.Length > FakeSampleService.MaxReasonLength)
            {
                return Error.Validation("Requests.ReasonTooLong", $"Shorten the reason to {FakeSampleService.MaxReasonLength} characters or fewer.");
            }

            var note = expired ? $". Expired on {piece.ExpiresOn:dd-MMM-yyyy}, issued because: {reason}" : string.Empty;
            samples[index] = FakeSampleService.WithPieces(
                sample,
                [piece with { State = PieceState.CheckedOut, HeldBy = request.RequestedBy, HeldSince = Today }],
                new SampleTransactionDto(
                    Today, "Checked out", piece.RemainingGrams, $"Piece #{piece.Number} to {request.RequestedBy}, request #{request.Id}{note}", UserName),
                UserName,
                clock.UtcNow,
                store.NextVersion());
            return null;
        }, PieceRequestStatus.Given, null);

        Log(result, "Request {RequestId} given by {UserId}", requestId);
        return Task.FromResult(result);
    }

    public Task<Result> RejectAsync(int requestId, string reason, CancellationToken ct)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        var result = trimmed.Length is 0 or > FakeSampleService.MaxReasonLength
            ? Result.Failure(Error.Validation(
                "Requests.RejectReason", $"Give a reason for rejecting, up to {FakeSampleService.MaxReasonLength} characters."))
            : Answer(requestId, (_, _, _) => null, PieceRequestStatus.Rejected, trimmed);

        Log(result, "Request {RequestId} rejected by {UserId}", requestId);
        return Task.FromResult(result);
    }

    public Task<Result> CancelAsync(int requestId, CancellationToken ct)
    {
        var result = store.Write((_, requests) =>
        {
            var index = requests.FindIndex(r => r.Id == requestId);
            if (index < 0)
            {
                return Result.Failure(NoSuchRequest());
            }

            var request = requests[index];
            if (!string.Equals(request.RequestedBy, UserName, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure(Error.Forbidden("Requests.NotYours", "Only the person who asked can cancel a request."));
            }

            if (request.Status != PieceRequestStatus.Pending)
            {
                return Result.Failure(AlreadyAnswered(request));
            }

            requests[index] = request with { Status = PieceRequestStatus.Cancelled, AnsweredBy = UserName, AnsweredOn = Today };
            return Result.Success();
        });

        Log(result, "Request {RequestId} cancelled by {UserId}", requestId);
        return Task.FromResult(result);
    }

    /// <summary>
    /// Request rule 3: answered once. <paramref name="change"/> returns an error to refuse, or null after
    /// changing the sample; the request and the sample are saved together.
    /// </summary>
    private Result Answer(
        int requestId, Func<StoredRequest, List<SampleDetailsDto>, int, Error?> change, PieceRequestStatus status, string? reason) =>
        store.Write((samples, requests) =>
        {
            var index = requests.FindIndex(r => r.Id == requestId);
            if (index < 0)
            {
                return Result.Failure(NoSuchRequest());
            }

            var request = requests[index];
            if (request.Status != PieceRequestStatus.Pending)
            {
                return Result.Failure(AlreadyAnswered(request));
            }

            var sampleIndex = samples.FindIndex(s => s.Id == request.SampleId);
            if (sampleIndex < 0)
            {
                return Result.Failure(FakeSampleService.NotFound());
            }

            if (change(request, samples, sampleIndex) is { } error)
            {
                return Result.Failure(error);
            }

            requests[index] = request with { Status = status, AnsweredBy = UserName, AnsweredOn = Today, Reason = reason };
            return Result.Success();
        });

    private PieceRequestDto? ToDto(StoredRequest r, List<SampleDetailsDto> samples)
    {
        var sample = samples.Find(s => s.Id == r.SampleId);
        var piece = sample?.Pieces.FirstOrDefault(p => p.Number == r.PieceNumber);
        return sample is null || piece is null ? null : new PieceRequestDto
        {
            Id = r.Id,
            SampleId = sample.Id,
            SampleCode = sample.Code,
            RmName = sample.RmName,
            PieceNumber = r.PieceNumber,
            RemainingGrams = piece.RemainingGrams,
            PieceExpired = piece.State is PieceState.InStock or PieceState.CheckedOut && piece.ExpiresOn < Today,
            RequestedBy = r.RequestedBy,
            RequestedOn = r.RequestedOn,
            Purpose = r.Purpose,
            Status = r.Status,
            AnsweredBy = r.AnsweredBy,
            AnsweredOn = r.AnsweredOn,
            Reason = r.Reason,
            UsedGrams = r.UsedGrams,
        };
    }

    private static Error NoSuchRequest() => Error.NotFound(
        "Requests.NotFound", "This request doesn't exist. Go back to Requests & Checkouts.");

    private static Error AlreadyAnswered(StoredRequest request) => Error.Conflict(
        "Requests.Answered",
        request.Status switch
        {
            PieceRequestStatus.Cancelled => $"{request.RequestedBy} cancelled this request. Reload the page.",
            PieceRequestStatus.Rejected => $"This request was already rejected by {request.AnsweredBy}. Reload the page.",
            _ => $"This request was already given by {request.AnsweredBy}. Reload the page.",
        });

    private void Log(Result result, string message, int requestId)
    {
        if (result.IsSuccess)
        {
#pragma warning disable CA2254 // The templates are constants passed in by the callers above.
            logger.LogInformation(message, requestId, currentUser.UserId);
#pragma warning restore CA2254
        }
    }
}
