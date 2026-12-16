using Beesline.BeeSample.Samples.Application.Requests;
using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging.Abstractions;

namespace Beesline.BeeSample.Samples.Tests.Samples;

/// <summary>
/// Request statuses and rules 1–10. Seeded requests: #1 Rina, rejected; #2 Lea, given and returned;
/// #3 Omar on SL-0112 #3, #4 Lea on SL-0103 #3 (expired piece), #5 Rina on SL-0104 #1, all pending.
/// Pieces out: SL-0102 #2 (Rina), SL-0107 #2 (Omar), SL-0109 #2 (Joel), SL-0112 #2 (Lea). Today is 15-Dec-2026.
/// </summary>
public class RequestServiceTests
{
    private static readonly DateOnly _today = new(2026, 12, 15);

    private readonly FakeSampleService.Store _store = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Overview_Admin_SeesEveryoneInTheRightOrder()
    {
        var overview = await Requests("Nadia Ferro").GetOverviewAsync(everyone: true, Ct);

        overview.Waiting.Select(r => r.Id).ShouldBe([3, 4, 5]);
        overview.Answered.Select(r => r.Id).ShouldBe([1, 2]);
        overview.Out.Count.ShouldBe(4);
        overview.Out.Select(p => p.DaysOut).ShouldBeInOrder(SortDirection.Descending);
        overview.Out.ShouldAllBe(p => p.IsOverdue);
    }

    [Fact]
    public async Task Overview_Formulator_SeesOnlyTheirOwn()
    {
        var overview = await Requests("Rina Takeda").GetOverviewAsync(everyone: false, Ct);

        overview.Waiting.ShouldHaveSingleItem().Id.ShouldBe(5);
        overview.Answered.ShouldHaveSingleItem().Id.ShouldBe(1);
        overview.Out.ShouldHaveSingleItem().SampleCode.ShouldBe("SL-0102");
    }

    [Fact]
    public async Task Request_InStockPiece_IsPendingAndShownOnTheSample()
    {
        var result = await Requests("Rina Takeda").RequestAsync(new RequestPieceCommand(7, 3, " Invented purpose: trial. "), Ct);

        result.Value.ShouldBe(6);
        (await Requests("Rina Takeda").GetPendingAsync(7, Ct)).ShouldBe([new PendingRequestDto(6, 3, "Rina Takeda")]);
        (await Requests("Rina Takeda").GetOverviewAsync(false, Ct)).Waiting.Single(r => r.Id == 6).Purpose.ShouldBe("Invented purpose: trial.");
    }

    [Fact]
    public async Task Request_PieceAlreadyRequested_IsRefused()
    {
        var result = await Requests("Joel Marsh").RequestAsync(new RequestPieceCommand(4, 1, null), Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("Piece #1 is requested by Rina Takeda. Choose another piece, or wait for an answer.");
    }

    [Theory]
    [InlineData(7, 2)]
    [InlineData(7, 1)]
    [InlineData(1, 1)]
    public async Task Request_PieceNotAvailable_IsRefused(int sampleId, int piece)
    {
        var result = await Requests("Rina Takeda").RequestAsync(new RequestPieceCommand(sampleId, piece, null), Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task Request_SomeoneWhoIsNotAFormulator_IsForbidden()
    {
        var result = await Requests("Nadia Ferro").RequestAsync(new RequestPieceCommand(7, 3, null), Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Forbidden);
    }

    [Fact]
    public async Task Give_ChecksThePieceOutToTheRequesterToday()
    {
        var result = await Requests("Nadia Ferro").GiveAsync(5, null, Ct);

        result.IsSuccess.ShouldBeTrue();
        var sample = await SampleAsync(4);
        sample.Pieces.Single(p => p.Number == 1).ShouldSatisfyAllConditions(
            p => p.State.ShouldBe(PieceState.CheckedOut),
            p => p.HeldBy.ShouldBe("Rina Takeda"),
            p => p.HeldSince.ShouldBe(_today));
        sample.Transactions[0].Description.ShouldBe("Piece #1 to Rina Takeda, request #5");
        var given = (await Requests("Nadia Ferro").GetOverviewAsync(true, Ct)).Answered[0];
        given.ShouldSatisfyAllConditions(
            r => r.Id.ShouldBe(5),
            r => r.Status.ShouldBe(PieceRequestStatus.Given),
            r => r.AnsweredBy.ShouldBe("Nadia Ferro"));
    }

    [Fact]
    public async Task Give_AlreadyAnswered_IsRefused()
    {
        await Requests("Nadia Ferro").GiveAsync(5, null, Ct);

        var second = await Requests("Nadia Ferro").GiveAsync(5, null, Ct);

        second.Errors.ShouldHaveSingleItem().Message.ShouldBe("This request was already given by Nadia Ferro. Reload the page.");
    }

    [Fact]
    public async Task Give_ExpiredPiece_NeedsAReasonThatIsKept()
    {
        var withoutReason = await Requests("Nadia Ferro").GiveAsync(4, null, Ct);
        var withReason = await Requests("Nadia Ferro").GiveAsync(4, "Invented reason: benchmark only.", Ct);

        withoutReason.Errors.ShouldHaveSingleItem().Message.ShouldContain("expired on 23-Nov-2026");
        withReason.IsSuccess.ShouldBeTrue();
        (await SampleAsync(3)).Transactions[0].Description.ShouldEndWith("issued because: Invented reason: benchmark only.");
    }

    [Fact]
    public async Task Reject_NeedsAReasonAndLeavesThePiece()
    {
        var withoutReason = await Requests("Nadia Ferro").RejectAsync(5, " ", Ct);
        var withReason = await Requests("Nadia Ferro").RejectAsync(5, "Invented reason: reserved.", Ct);

        withoutReason.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Validation);
        withReason.IsSuccess.ShouldBeTrue();
        (await SampleAsync(4)).Pieces.Single(p => p.Number == 1).State.ShouldBe(PieceState.InStock);
        (await Requests("Nadia Ferro").GetOverviewAsync(true, Ct)).Answered[0].Reason.ShouldBe("Invented reason: reserved.");
    }

    [Fact]
    public async Task Cancel_OwnRequest_IsWithdrawn()
    {
        var result = await Requests("Rina Takeda").CancelAsync(5, Ct);

        result.IsSuccess.ShouldBeTrue();
        (await Requests("Rina Takeda").GetPendingAsync(4, Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancel_SomeoneElsesRequest_IsForbidden()
    {
        var result = await Requests("Rina Takeda").CancelAsync(4, Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Forbidden);
    }

    [Fact]
    public async Task Return_OfAGivenPiece_ClosesTheRequestWithTheGramsUsed()
    {
        await Requests("Nadia Ferro").GiveAsync(5, null, Ct);
        var sample = await SampleAsync(4);

        await Samples().ReturnAsync(
            new ReturnPieceCommand { SampleId = 4, RowVersion = sample.RowVersion, PieceNumber = 1, ReturnedOn = _today, UsedGrams = 12.5m }, Ct);

        var closed = (await Requests("Nadia Ferro").GetOverviewAsync(true, Ct)).Answered.Single(r => r.Id == 5);
        closed.Status.ShouldBe(PieceRequestStatus.Returned);
        closed.UsedGrams.ShouldBe(12.5m);
    }

    [Fact]
    public async Task DirectCheckOut_OfARequestedPiece_IsRefused()
    {
        var sample = await SampleAsync(4);

        var result = await Samples().CheckOutAsync(
            new CheckOutPieceCommand { SampleId = 4, RowVersion = sample.RowVersion, PieceNumber = 1, Formulator = "Joel Marsh", CheckedOutOn = _today }, Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe(
            "Piece #1 is requested by Rina Takeda. Give or reject the request on Requests & Checkouts first.");
    }

    [Fact]
    public async Task DiscardPieces_IncludingARequestedPiece_IsRefused()
    {
        var sample = await SampleAsync(4);

        var result = await Samples().DiscardPiecesAsync(
            new DiscardPiecesCommand { SampleId = 4, RowVersion = sample.RowVersion, PieceNumbers = [1, 2], Reason = "Invented reason." }, Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
        (await SampleAsync(4)).Pieces.Single(p => p.Number == 2).State.ShouldBe(PieceState.InStock);
    }

    private FakeRequestService Requests(string user) =>
        new(_store, new StubUser(user), new StubClock(), NullLogger<FakeRequestService>.Instance);

    private FakeSampleService Samples() =>
        new(_store, new StubUser("Nadia Ferro"), new StubClock(), NullLogger<FakeSampleService>.Instance);

    private async Task<SampleDetailsDto> SampleAsync(int id) => (await Samples().GetAsync(id, Ct)).Value;

    private sealed class StubUser(string name) : ICurrentUser
    {
        public bool IsAuthenticated => true;

        public string? UserId => "00000000-0000-0000-0000-00000000a001";

        public string? DisplayName => name;
    }

    private sealed class StubClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
    }
}
