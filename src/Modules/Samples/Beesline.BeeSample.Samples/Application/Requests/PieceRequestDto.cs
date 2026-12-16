namespace Beesline.BeeSample.Samples.Application.Requests;

/// <summary>Request statuses (Requests &amp; Checkouts). Each request is answered once.</summary>
public enum PieceRequestStatus
{
    Pending = 1,
    Given = 2,
    Rejected = 3,
    Cancelled = 4,

    /// <summary>Given and returned: the return was logged with the grams used.</summary>
    Returned = 5,
}

/// <summary>A formulator's request for one piece, with what the Admin did about it.</summary>
public sealed record PieceRequestDto
{
    public required int Id { get; init; }

    public required int SampleId { get; init; }

    public required string SampleCode { get; init; }

    public required string RmName { get; init; }

    public required int PieceNumber { get; init; }

    /// <summary>What the piece has left now.</summary>
    public required decimal RemainingGrams { get; init; }

    /// <summary>The piece is past its expiry date today, so giving it needs a reason (D5).</summary>
    public required bool PieceExpired { get; init; }

    public required string RequestedBy { get; init; }

    public required DateOnly RequestedOn { get; init; }

    public string? Purpose { get; init; }

    public required PieceRequestStatus Status { get; init; }

    public string? AnsweredBy { get; init; }

    public DateOnly? AnsweredOn { get; init; }

    /// <summary>Why it was rejected.</summary>
    public string? Reason { get; init; }

    /// <summary>Grams used, once the given piece is back.</summary>
    public decimal? UsedGrams { get; init; }
}

/// <summary>A piece out with a formulator, for the "Out with formulators" section.</summary>
public sealed record CheckedOutPieceDto(
    int SampleId, string SampleCode, string RmName, int PieceNumber, decimal RemainingGrams, string HeldBy, DateOnly HeldSince, int DaysOut)
{
    /// <summary>Current rule 1: a warning from 10 full days out.</summary>
    public const int WarningDays = 10;

    /// <summary>Current rule 1: overdue from 14 full days out. Fixed for now (D7, recommended).</summary>
    public const int OverdueDays = 14;

    public bool IsOverdue => DaysOut >= OverdueDays;

    public bool IsLate => DaysOut >= WarningDays;
}

/// <summary>
/// The Requests &amp; Checkouts screen. The Admin sees everyone's; a formulator sees only their own.
/// Waiting is oldest first, Out is longest out first, Answered is newest first.
/// </summary>
public sealed record RequestsOverviewDto(
    IReadOnlyList<PieceRequestDto> Waiting, IReadOnlyList<CheckedOutPieceDto> Out, IReadOnlyList<PieceRequestDto> Answered);

/// <summary>A pending request on a piece, for the sample's Stock tab.</summary>
public sealed record PendingRequestDto(int RequestId, int PieceNumber, string RequestedBy);

/// <summary>Ask for one in-stock piece (request rule 1). The requester is the signed-in formulator.</summary>
public sealed record RequestPieceCommand(int SampleId, int PieceNumber, string? Purpose);
