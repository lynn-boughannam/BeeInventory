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
