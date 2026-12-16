using Beesline.BeeSample.Samples.Application.Samples;
using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging.Abstractions;

namespace Beesline.BeeSample.Samples.Tests.Samples;

/// <summary>
/// The Stage A service behaves as the screens need: search, filters, paging and the sample rules.
/// The seed data has 18 samples, SL-0101 to SL-0118: 16 active (3 with zero stock, SL-0118 never received)
/// and 2 discarded. SL-0102, SL-0107, SL-0109 and SL-0112 each have a piece checked out.
/// </summary>
public class FakeSampleServiceTests
{
    private static readonly DateTime _now = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListAsync_NoFilters_ReturnsActiveSamplesNewestFirst()
    {
        var result = await CreateService().ListAsync(new SampleListQuery(), Ct);

        result.TotalCount.ShouldBe(16);
        result.Items[0].Code.ShouldBe("SL-0118");
        result.Items.ShouldAllBe(s => !s.IsDiscarded);
    }

    [Fact]
    public async Task ListAsync_DiscardedFilter_ReturnsOnlyDiscardedSamples()
    {
        var result = await CreateService().ListAsync(new SampleListQuery { Status = SampleStatusFilter.Discarded }, Ct);

        result.Items.Select(s => s.Code).ShouldBe(["SL-0117", "SL-0101"]);
    }

    [Fact]
    public async Task ListAsync_ZeroStockOnly_ReturnsActiveSamplesWithNothingLeft()
    {
        var result = await CreateService().ListAsync(new SampleListQuery { ZeroStockOnly = true }, Ct);

        result.TotalCount.ShouldBe(3);
        result.Items.ShouldAllBe(s => s.RemainingGrams == 0);
    }

    [Theory]
    [InlineData("velvet fig", "SL-0107")]
    [InlineData("SN-26-0049", "SL-0107")]
    [InlineData("Saltmarsh", "SL-0108")]
    public async Task ListAsync_Search_MatchesNameSerialNumberAndSupplier(string term, string code)
    {
        var result = await CreateService().ListAsync(new SampleListQuery { Search = term }, Ct);

        result.Items.ShouldHaveSingleItem().Code.ShouldBe(code);
    }

    [Fact]
    public async Task ListAsync_SearchByInciName_FindsSamplesUsingTheIngredient()
    {
        var result = await CreateService().ListAsync(new SampleListQuery { Search = "Tidal Kelp" }, Ct);

        result.Items.ShouldNotBeEmpty();
        result.Items.ShouldAllBe(s => s.Code.StartsWith("SL-", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ListAsync_SortByNameDescending_SortsByRmName()
    {
        var result = await CreateService().ListAsync(new SampleListQuery { Sort = SampleListQuery.SortByName, Desc = true, PageSize = 100 }, Ct);

        result.Items.Select(s => s.RmName).ShouldBe(result.Items.Select(s => s.RmName).OrderByDescending(n => n, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CreateAsync_ValidSample_AssignsTheNextCode()
    {
        var service = CreateService();

        var id = (await service.CreateAsync(NewSample(), Ct)).Value;

        var sample = (await service.GetAsync(id, Ct)).Value;
        sample.Code.ShouldBe("SL-0119");
        sample.Status.ShouldBe(SampleStatus.Active);
        sample.Pieces.ShouldBeEmpty();
        sample.Audit.CreatedBy.ShouldBe("Nadia Ferro");
    }

    [Fact]
    public async Task CreateAsync_FragranceWithoutOrientation_AsksForIt()
    {
        var result = await CreateService().CreateAsync(NewSample() with { Category = SampleCategory.Fragrance, Orientation = null }, Ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Message.ShouldBe("Choose the fragrance orientation.");
        error.Field.ShouldBe(nameof(SampleFields.Orientation));
    }

    [Fact]
    public async Task CreateAsync_OrientationOnANonFragrance_IsDropped()
    {
        var service = CreateService();

        var id = (await service.CreateAsync(NewSample() with { Category = SampleCategory.Wax, Orientation = FragranceOrientation.Woody }, Ct)).Value;

        (await service.GetAsync(id, Ct)).Value.Orientation.ShouldBeNull();
    }

    [Fact]
    public async Task CreateAsync_NoIngredients_IsRefused()
    {
        var result = await CreateService().CreateAsync(NewSample() with { IngredientIds = [] }, Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("Choose at least one INCI ingredient.");
    }

    [Fact]
    public async Task CreateAsync_UnknownSupplier_IsRefused()
    {
        var result = await CreateService().CreateAsync(NewSample() with { SupplierId = 99 }, Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe(nameof(SampleFields.SupplierId));
    }

    [Fact]
    public async Task UpdateAsync_FreshRowVersion_SavesTheChange()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(3, Ct)).Value;

        var result = await service.UpdateAsync(UpdateFrom(sample) with { RmName = "Glacier Mint Oil (invented)" }, Ct);

        result.IsSuccess.ShouldBeTrue();
        var saved = (await service.GetAsync(3, Ct)).Value;
        saved.RmName.ShouldBe("Glacier Mint Oil (invented)");
        saved.Pieces.Count.ShouldBe(sample.Pieces.Count);
        saved.Audit.ModifiedAtUtc.ShouldBe(_now);
    }

    [Fact]
    public async Task UpdateAsync_StaleRowVersion_IsRefusedAsChanged()
    {
        var service = CreateService();
        var opened = (await service.GetAsync(3, Ct)).Value;
        await service.UpdateAsync(UpdateFrom(opened) with { RmName = "First change" }, Ct);

        var result = await service.UpdateAsync(UpdateFrom(opened) with { RmName = "Second change" }, Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task UpdateAsync_DiscardedSample_IsRefused()
    {
        var service = CreateService();
        var discarded = (await service.GetAsync(1, Ct)).Value;

        var result = await service.UpdateAsync(UpdateFrom(discarded), Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("Restore it to the library first");
    }

    [Fact]
    public async Task DiscardAsync_WithReason_DiscardsAndRecordsWhoAndWhy()
    {
        var service = CreateService();

        var result = await service.DiscardAsync(3, "  Invented reason: smells off.  ", Ct);

        result.IsSuccess.ShouldBeTrue();
        var sample = (await service.GetAsync(3, Ct)).Value;
        sample.Status.ShouldBe(SampleStatus.Discarded);
        sample.Discard.ShouldBe(new SampleDiscardDto("Invented reason: smells off.", "Nadia Ferro", _now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task DiscardAsync_NoReason_IsRefused(string reason)
    {
        var result = await CreateService().DiscardAsync(3, reason, Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldStartWith("Give a reason for discarding");
    }

    [Fact]
    public async Task DiscardAsync_ReasonTooLong_IsRefused()
    {
        var result = await CreateService().DiscardAsync(3, new string('a', FakeSampleService.MaxReasonLength + 1), Ct);

        result.IsFailure.ShouldBeTrue();
    }

    [Fact]
    public async Task DiscardAsync_PieceStillCheckedOut_IsRefusedWithWhoHasIt()
    {
        var result = await CreateService().DiscardAsync(7, "Invented reason", Ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Type.ShouldBe(ErrorType.Conflict);
        error.Message.ShouldContain("piece #2 with");
    }

    [Fact]
    public async Task RestoreAsync_DiscardedSample_IsActiveAgain()
    {
        var service = CreateService();

        var result = await service.RestoreAsync(1, Ct);

        result.IsSuccess.ShouldBeTrue();
        var sample = (await service.GetAsync(1, Ct)).Value;
        sample.Status.ShouldBe(SampleStatus.Active);
        sample.Discard.ShouldBeNull();
    }

    [Fact]
    public async Task RestoreAsync_ActiveSample_IsRefused()
    {
        var result = await CreateService().RestoreAsync(3, Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task DeleteAsync_SampleWithoutHistory_RemovesIt()
    {
        var service = CreateService();

        var result = await service.DeleteAsync(18, Ct);

        result.IsSuccess.ShouldBeTrue();
        (await service.GetAsync(18, Ct)).IsFailure.ShouldBeTrue();
    }

    [Fact]
    public async Task DeleteAsync_SampleWithHistory_SaysToDiscardInstead()
    {
        var result = await CreateService().DeleteAsync(3, Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("Discard it instead");
    }

    [Fact]
    public async Task GetAsync_UnknownId_IsNotFound()
    {
        var result = await CreateService().GetAsync(999, Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task GetLookupsAsync_Always_OffersEveryListAndTheIngredients()
    {
        var lookups = await CreateService().GetLookupsAsync(Ct);

        lookups.Suppliers.ShouldNotBeEmpty();
        lookups.Functions.ShouldNotBeEmpty();
        lookups.PhysicalForms.ShouldNotBeEmpty();
        lookups.Projects.ShouldNotBeEmpty();
        lookups.Ingredients[0].Name.ShouldBe("Lunaria Seed Ester · INCI0001");
    }

    [Fact]
    public async Task ReceiveAsync_FirstDelivery_AddsEqualPiecesAndShelvesTheSample()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(18, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample) with { ShelfLocation = "g1" }, Ct);

        result.IsSuccess.ShouldBeTrue();
        var received = (await service.GetAsync(18, Ct)).Value;
        received.Pieces.Select(p => p.ReceivedGrams).ShouldBe([33.33m, 33.33m, 33.34m]);
        received.Pieces.Select(p => p.Number).ShouldBe([1, 2, 3]);
        received.Pieces.ShouldAllBe(p => p.SerialNumber == "SN-26-0120" && p.State == PieceState.InStock);
        received.RemainingGrams.ShouldBe(100m);
        received.ShelfLocation.ShouldBe("G1");
        received.Locations.ShouldHaveSingleItem().Location.ShouldBe("G1");
        received.Transactions.ShouldHaveSingleItem().Description.ShouldBe("3 pieces, serial SN-26-0120, batch B-TEST-1");
    }

    [Fact]
    public async Task ReceiveAsync_DiscardedSamplesPlace_IsFreeAgain()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(18, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample) with { ShelfLocation = "G1-2" }, Ct);

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task GetShelfChoicesAsync_CountsActiveSamplesOnly()
    {
        var cells = (await CreateService().GetShelfChoicesAsync(18, Ct)).Cells;

        // G1-1 holds an active sample; G1-2's sample is discarded, so it frees its place.
        cells.Single(c => c.Cell == "G1").ShouldBe(new ShelfCellDto("G1", 1, 6, "G1", "Extract"));
        cells.Single(c => c.Cell == "A1").ShouldBe(new ShelfCellDto("A1", 0, 6, "A1", "Chemicals"));
        cells.Single(c => c.Cell == "J5").Zone.ShouldBeNull();
        cells.Count.ShouldBe(50);
    }

    [Fact]
    public async Task GetShelfChoicesAsync_OrganicSample_IsSuggestedTheOrganicZone()
    {
        // SL-0118 is an Organic extract: source comes before category, so it goes to Organic, not Extract.
        var choices = await CreateService().GetShelfChoicesAsync(18, Ct);

        choices.Zone.ShouldBe("Organic");
        choices.ZoneRange.ShouldBe("F1–F2");
        choices.Suggested.ShouldBe("F1");
    }

    [Fact]
    public async Task GetShelfChoicesAsync_AfterShelving_TheCellHasOneMoreUsed()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(18, Ct)).Value;
        await service.ReceiveAsync(Delivery(sample) with { ShelfLocation = "G1" }, Ct);

        var g1 = (await service.GetShelfChoicesAsync(18, Ct)).Cells.Single(c => c.Cell == "G1");

        g1.Used.ShouldBe(2);
        g1.NextPlace.ShouldBe("G1-2");
    }

    [Fact]
    public async Task ReceiveAsync_CellOutsideTheSuggestedZone_IsAllowed()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(18, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample) with { ShelfLocation = "A1" }, Ct);

        result.IsSuccess.ShouldBeTrue();
        (await service.GetAsync(18, Ct)).Value.ShelfLocation.ShouldBe("A1");
    }

    [Fact]
    public async Task ReceiveAsync_TakenPlace_IsRefused()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(18, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample) with { ShelfLocation = "G1-1" }, Ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Field.ShouldBe("ShelfLocation");
        error.Message.ShouldBe("G1-1 was just taken. Choose G1 again to get its next free place, or another cell.");
    }

    [Fact]
    public async Task ReceiveAsync_FirstDeliveryWithoutPlace_AsksForIt()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(18, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample), Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe("ShelfLocation");
    }

    [Fact]
    public async Task ReceiveAsync_MoreOfAnExistingSample_NumbersOnAndKeepsTheFirstReceptionDate()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(7, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample) with { PieceWeights = [40m, 60m], PieceCount = 2 }, Ct);

        result.IsSuccess.ShouldBeTrue();
        var received = (await service.GetAsync(7, Ct)).Value;
        received.Pieces.Count.ShouldBe(6);
        received.Pieces.TakeLast(2).Select(p => (p.Number, p.ReceivedGrams)).ShouldBe([(5, 40m), (6, 60m)]);
        received.FirstReceivedOn.ShouldBe(sample.FirstReceivedOn);
        received.LastReceivedOn.ShouldBe(new DateOnly(2026, 12, 14));
        received.ShelfLocation.ShouldBe(sample.ShelfLocation);
        received.Locations.Count.ShouldBe(sample.Locations.Count);
    }

    [Fact]
    public async Task ReceiveAsync_WeightsThatDontAddUp_SaysByHowMuch()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(7, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample) with { PieceWeights = [50m, 49.99m], PieceCount = 2 }, Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe(
            "The piece weights add up to 99.99 g, not 100.00 g. Correct a weight or the quantity.");
    }

    [Fact]
    public async Task ReceiveAsync_WrongNumberOfWeights_IsRefused()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(7, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample) with { PieceWeights = [100m] }, Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("Enter one weight per piece: 3 pieces, 1 weights.");
    }

    [Fact]
    public async Task ReceiveAsync_ExpiryNotAfterReception_IsRefused()
    {
        var service = CreateService();
        var sample = (await service.GetAsync(7, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample) with { ExpiresOn = new DateOnly(2026, 12, 14) }, Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe("ExpiresOn");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10.005)]
    public async Task ReceiveAsync_InvalidQuantity_IsRefused(decimal grams)
    {
        var service = CreateService();
        var sample = (await service.GetAsync(7, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(sample) with { QuantityGrams = grams }, Ct);

        result.Errors.ShouldHaveSingleItem().Field.ShouldBe("QuantityGrams");
    }

    [Fact]
    public async Task ReceiveAsync_SampleChangedSinceTheFormOpened_IsRefused()
    {
        var service = CreateService();
        var opened = (await service.GetAsync(7, Ct)).Value;
        await service.ReceiveAsync(Delivery(opened), Ct);

        var result = await service.ReceiveAsync(Delivery(opened), Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task ReceiveAsync_DiscardedSample_IsRefused()
    {
        var service = CreateService();
        var discarded = (await service.GetAsync(1, Ct)).Value;

        var result = await service.ReceiveAsync(Delivery(discarded), Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("Restore it to the library first");
    }

    private static ReceiveDeliveryCommand Delivery(SampleDetailsDto sample) => new()
    {
        SampleId = sample.Id,
        RowVersion = sample.RowVersion,
        ReceivedOn = new DateOnly(2026, 12, 14),
        ExpiresOn = new DateOnly(2027, 12, 31),
        Batch = " B-TEST-1 ",
        QuantityGrams = 100m,
        PieceCount = 3,
    };

    private static FakeSampleService CreateService() =>
        new(new FakeSampleService.Store(), new StubUser(), new StubClock(), NullLogger<FakeSampleService>.Instance);

    private static CreateSampleCommand NewSample() => new()
    {
        RmName = "Invented Test Butter",
        Category = SampleCategory.Oils,
        Source = SampleSource.Organic,
        SupplierId = 1,
        FunctionId = 1,
        PhysicalFormId = 1,
        ProjectId = 1,
        HazardClass = HazardClass.NonHazardous,
        DocumentsAvailable = true,
        IngredientIds = [1, 2],
    };

    private static UpdateSampleCommand UpdateFrom(SampleDetailsDto s) => new()
    {
        Id = s.Id,
        RowVersion = s.RowVersion,
        RmName = s.RmName,
        Category = s.Category,
        Orientation = s.Orientation,
        Source = s.Source,
        SupplierId = s.Supplier.Id,
        FunctionId = s.Function.Id,
        PhysicalFormId = s.PhysicalForm.Id,
        ProjectId = s.Project.Id,
        HazardClass = s.HazardClass,
        DocumentsAvailable = s.DocumentsAvailable,
        IngredientIds = [.. s.Ingredients.Select(i => i.IngredientId)],
    };

    private sealed class StubUser : ICurrentUser
    {
        public bool IsAuthenticated => true;

        public string? UserId => "00000000-0000-0000-0000-00000000a001";

        public string? DisplayName => "Nadia Ferro";
    }

    private sealed class StubClock : IClock
    {
        public DateTime UtcNow => _now;
    }
}
