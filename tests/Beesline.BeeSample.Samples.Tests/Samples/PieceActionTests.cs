using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging.Abstractions;

namespace Beesline.BeeSample.Samples.Tests.Samples;

/// <summary>
/// Piece statuses and the checkout rules: check out, return with usage, discard pieces.
/// SL-0107 (id 7): piece #1 depleted, #2 checked out to Omar Selim with 18.40 g left, #3 and #4 in stock (25 g each).
/// SL-0103 (id 3): three in-stock pieces that expired on 23-Nov-2026. SL-0101 (id 1) is discarded.
/// Today is 15-Dec-2026.
/// </summary>
public class PieceActionTests
{
    private static readonly DateOnly _today = new(2026, 12, 15);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CheckOut_InStockPiece_GoesToTheFormulatorWithoutChangingStock()
    {
        var service = CreateService();
        var before = await SampleAsync(service, 7);

        var result = await service.CheckOutAsync(CheckOut(before, 3), Ct);

        result.IsSuccess.ShouldBeTrue();
        var after = await SampleAsync(service, 7);
        after.Pieces.Single(p => p.Number == 3).ShouldSatisfyAllConditions(
            p => p.State.ShouldBe(PieceState.CheckedOut),
            p => p.HeldBy.ShouldBe("Rina Takeda"),
            p => p.HeldSince.ShouldBe(new DateOnly(2026, 12, 14)));
        after.RemainingGrams.ShouldBe(before.RemainingGrams);
        after.Transactions[0].ShouldBe(new SampleTransactionDto(new DateOnly(2026, 12, 14), "Checked out", 25m, "Piece #3 to Rina Takeda", "Nadia Ferro"));
    }

    [Theory]
    [InlineData(2, "Piece #2 is checked out to Omar Selim. Log its return first.")]
    [InlineData(1, "Piece #1 is depleted: nothing is left of it.")]
    public async Task CheckOut_PieceNotInStock_IsRefused(int piece, string message)
    {
        var service = CreateService();

        var result = await service.CheckOutAsync(CheckOut(await SampleAsync(service, 7), piece), Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe(message);
    }

    [Fact]
    public async Task CheckOut_FutureDate_IsRefused()
    {
        var service = CreateService();

        var result = await service.CheckOutAsync(CheckOut(await SampleAsync(service, 7), 3) with { CheckedOutOn = _today.AddDays(1) }, Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe("CheckedOutOn");
    }

    [Fact]
    public async Task CheckOut_SomeoneWhoIsNotAFormulator_IsRefused()
    {
        var service = CreateService();

        var result = await service.CheckOutAsync(CheckOut(await SampleAsync(service, 7), 3) with { Formulator = "Invented Visitor" }, Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe("Formulator");
    }

    [Fact]
    public async Task CheckOut_ExpiredPieceWithoutReason_AsksForOne()
    {
        var service = CreateService();

        var result = await service.CheckOutAsync(CheckOut(await SampleAsync(service, 3), 1), Ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Field.ShouldBe("ExpiredReason");
        error.Message.ShouldContain("expired on 23-Nov-2026");
    }

    [Fact]
    public async Task CheckOut_ExpiredPieceWithReason_IsIssuedAndTheReasonKept()
    {
        var service = CreateService();

        var result = await service.CheckOutAsync(
            CheckOut(await SampleAsync(service, 3), 1) with { ExpiredReason = "Invented reason: stability test." }, Ct);

        result.IsSuccess.ShouldBeTrue();
        (await SampleAsync(service, 3)).Transactions[0].Description
            .ShouldBe("Piece #1 to Rina Takeda. Expired on 23-Nov-2026, issued because: Invented reason: stability test.");
    }

    [Fact]
    public async Task CheckOut_FormOpenedBeforeAnotherChange_IsRefused()
    {
        var service = CreateService();
        var stale = await SampleAsync(service, 7);
        await service.CheckOutAsync(CheckOut(stale, 3), Ct);

        var result = await service.CheckOutAsync(CheckOut(stale, 4), Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task CheckOut_UnknownPiece_IsNotFound()
    {
        var service = CreateService();

        var result = await service.CheckOutAsync(CheckOut(await SampleAsync(service, 7), 99), Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task CheckOut_DiscardedSample_IsRefused()
    {
        var service = CreateService();

        var result = await service.CheckOutAsync(CheckOut(await SampleAsync(service, 1), 2), Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("Restore it to the library first");
    }

    [Fact]
    public async Task Return_SomeUsed_GoesBackInStockAndStockDrops()
    {
        var service = CreateService();
        var before = await SampleAsync(service, 7);

        var result = await service.ReturnAsync(Return(before, 2, 8.4m), Ct);

        result.IsSuccess.ShouldBeTrue();
        var after = await SampleAsync(service, 7);
        after.Pieces.Single(p => p.Number == 2).ShouldBe(before.Pieces.Single(p => p.Number == 2) with
        {
            RemainingGrams = 10m,
            State = PieceState.InStock,
            HeldBy = null,
            HeldSince = null,
        });
        after.RemainingGrams.ShouldBe(before.RemainingGrams - 8.4m);
        after.Transactions[0].ShouldBe(new SampleTransactionDto(
            new DateOnly(2026, 12, 14), "Returned", 8.4m, "Piece #2 returned by Omar Selim, 8.40 g used, 10.00 g left", "Nadia Ferro"));
    }

    [Fact]
    public async Task Return_EverythingUsed_DepletesThePiece()
    {
        var service = CreateService();

        await service.ReturnAsync(Return(await SampleAsync(service, 7), 2, 18.4m), Ct);

        var piece = (await SampleAsync(service, 7)).Pieces.Single(p => p.Number == 2);
        piece.State.ShouldBe(PieceState.Depleted);
        piece.RemainingGrams.ShouldBe(0m);
    }

    [Fact]
    public async Task Return_Untouched_KeepsTheQuantity()
    {
        var service = CreateService();

        await service.ReturnAsync(Return(await SampleAsync(service, 7), 2, 0m), Ct);

        var piece = (await SampleAsync(service, 7)).Pieces.Single(p => p.Number == 2);
        piece.State.ShouldBe(PieceState.InStock);
        piece.RemainingGrams.ShouldBe(18.4m);
    }

    [Theory]
    [InlineData(18.41)]
    [InlineData(-1)]
    [InlineData(1.005)]
    public async Task Return_UsageOutsideWhatIsLeft_IsRefused(decimal used)
    {
        var service = CreateService();

        var result = await service.ReturnAsync(Return(await SampleAsync(service, 7), 2, used), Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe("UsedGrams");
    }

    [Fact]
    public async Task Return_DatedBeforeTheCheckout_IsRefused()
    {
        var service = CreateService();

        var result = await service.ReturnAsync(Return(await SampleAsync(service, 7), 2, 1m) with { ReturnedOn = new DateOnly(2026, 8, 1) }, Ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Field.ShouldBe("ReturnedOn");
        error.Message.ShouldBe("The return date can't be before it was checked out (30-Aug-2026).");
    }

    [Fact]
    public async Task Return_PieceNotCheckedOut_IsRefused()
    {
        var service = CreateService();

        var result = await service.ReturnAsync(Return(await SampleAsync(service, 7), 3, 1m), Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task DiscardPieces_InStock_AreDiscardedWithOneHistoryEntry()
    {
        var service = CreateService();
        var before = await SampleAsync(service, 7);

        var result = await service.DiscardPiecesAsync(Discard(before, [4, 3]), Ct);

        result.IsSuccess.ShouldBeTrue();
        var after = await SampleAsync(service, 7);
        after.Pieces.Where(p => p.Number >= 3).ShouldAllBe(p => p.State == PieceState.Discarded);
        after.RemainingGrams.ShouldBe(before.RemainingGrams - 50m);
        after.Transactions[0].ShouldBe(new SampleTransactionDto(
            _today, "Discarded", 50m, "Pieces #3, #4 discarded: Invented reason: contaminated.", "Nadia Ferro"));
    }

    [Fact]
    public async Task DiscardPieces_OneCheckedOut_DiscardsNothing()
    {
        var service = CreateService();

        var result = await service.DiscardPiecesAsync(Discard(await SampleAsync(service, 7), [2, 3]), Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("Piece #2 is checked out to Omar Selim. Log its return first.");
        (await SampleAsync(service, 7)).Pieces.Single(p => p.Number == 3).State.ShouldBe(PieceState.InStock);
    }

    [Fact]
    public async Task DiscardPieces_WithoutReason_AsksForOne()
    {
        var service = CreateService();

        var result = await service.DiscardPiecesAsync(Discard(await SampleAsync(service, 7), [3]) with { Reason = "  " }, Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe("Reason");
    }

    [Fact]
    public async Task DiscardPieces_NoneChosen_AsksForOne()
    {
        var service = CreateService();

        var result = await service.DiscardPiecesAsync(Discard(await SampleAsync(service, 7), []), Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe("PieceNumbers");
    }

    [Fact]
    public async Task List_SampleWithExpiredPieces_CountsThem()
    {
        var rows = (await CreateService().ListAsync(new SampleListQuery { PageSize = 100 }, Ct)).Items;

        rows.Single(r => r.Code == "SL-0103").ExpiredPieces.ShouldBe(3);
        rows.Single(r => r.Code == "SL-0107").ExpiredPieces.ShouldBe(0);
    }

    [Fact]
    public async Task ExpiredPieces_DiscardedPiecesNoLongerCount()
    {
        var service = CreateService();
        await service.DiscardPiecesAsync(Discard(await SampleAsync(service, 3), [1]), Ct);

        (await SampleAsync(service, 3)).ExpiredPieces(_today).ShouldBe(2);
    }

    [Fact]
    public async Task ExpiredPieces_NewDeliveryKeepsItsOwnExpiry()
    {
        var service = CreateService();
        var sample = await SampleAsync(service, 3);
        await service.ReceiveAsync(
            new ReceiveDeliveryCommand
            {
                SampleId = 3,
                RowVersion = sample.RowVersion,
                ReceivedOn = _today,
                ExpiresOn = new DateOnly(2027, 12, 31),
                Batch = "B-TEST-2",
                QuantityGrams = 50m,
                PieceCount = 2,
            },
            Ct);

        var after = await SampleAsync(service, 3);
        after.ExpiredPieces(_today).ShouldBe(3);
        after.Pieces.Where(p => p.Number > 3).ShouldAllBe(p => p.ExpiresOn == new DateOnly(2027, 12, 31));
    }

    [Fact]
    public async Task GetFormulatorsAsync_ListsThePeoplePiecesGoTo()
    {
        (await CreateService().GetFormulatorsAsync(Ct)).ShouldBe(["Joel Marsh", "Lea Brandt", "Omar Selim", "Rina Takeda"]);
    }

    private static async Task<SampleDetailsDto> SampleAsync(FakeSampleService service, int id) => (await service.GetAsync(id, Ct)).Value;

    private static CheckOutPieceCommand CheckOut(SampleDetailsDto sample, int piece) => new()
    {
        SampleId = sample.Id,
        RowVersion = sample.RowVersion,
        PieceNumber = piece,
        Formulator = "rina takeda ",
        CheckedOutOn = new DateOnly(2026, 12, 14),
    };

    private static ReturnPieceCommand Return(SampleDetailsDto sample, int piece, decimal used) => new()
    {
        SampleId = sample.Id,
        RowVersion = sample.RowVersion,
        PieceNumber = piece,
        ReturnedOn = new DateOnly(2026, 12, 14),
        UsedGrams = used,
    };

    private static DiscardPiecesCommand Discard(SampleDetailsDto sample, int[] pieces) => new()
    {
        SampleId = sample.Id,
        RowVersion = sample.RowVersion,
        PieceNumbers = pieces,
        Reason = " Invented reason: contaminated. ",
    };

    private static FakeSampleService CreateService() =>
        new(new FakeSampleService.Store(), new StubUser(), new StubClock(), NullLogger<FakeSampleService>.Instance);

    private sealed class StubUser : ICurrentUser
    {
        public bool IsAuthenticated => true;

        public string? UserId => "00000000-0000-0000-0000-00000000a001";

        public string? DisplayName => "Nadia Ferro";
    }

    private sealed class StubClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);
    }
}
