using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.Ingredients.Domain;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.Extensions.Logging.Abstractions;

namespace Beesline.BeeSample.Ingredients.Tests.Ingredients;

/// <summary>
/// The Stage A service behaves as the screens need: filters, search, paging and the ingredient rules.
/// The seed data has 24 ingredients: 22 active, 2 inactive, 4 with no dossier data.
/// </summary>
public class FakeIngredientServiceTests
{
    private static readonly DateTime _now = new(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListAsync_NoFilters_ReturnsActiveIngredientsByCode()
    {
        var result = await CreateService().ListAsync(new IngredientListQuery(), Ct);

        result.TotalCount.ShouldBe(22);
        result.Items[0].Code.ShouldBe("INCI0001");
        result.Items.ShouldAllBe(i => i.IsActive);
    }

    [Fact]
    public async Task ListAsync_InactiveFilter_ReturnsOnlyInactiveIngredients()
    {
        var result = await CreateService().ListAsync(new IngredientListQuery { Status = IngredientStatusFilter.Inactive }, Ct);

        result.TotalCount.ShouldBe(2);
        result.Items.ShouldAllBe(i => !i.IsActive);
    }

    [Fact]
    public async Task ListAsync_IncompleteOnly_ReturnsIngredientsWithoutDossierData()
    {
        var result = await CreateService().ListAsync(new IngredientListQuery { IncompleteOnly = true }, Ct);

        result.TotalCount.ShouldBe(4);
        result.Items.ShouldAllBe(i => i.IsIncomplete);
    }

    [Fact]
    public async Task ListAsync_SearchByCasNumber_FindsTheIngredient()
    {
        var result = await CreateService().ListAsync(new IngredientListQuery { Search = " 9902-24 " }, Ct);

        result.Items.ShouldHaveSingleItem().InciName.ShouldBe("Polyglyceryl-7 Moonate");
    }

    [Fact]
    public async Task ListAsync_LastPage_ReturnsTheRemainder()
    {
        var result = await CreateService().ListAsync(new IngredientListQuery { Page = 3, PageSize = 10 }, Ct);

        result.Items.Count.ShouldBe(2);
        result.HasNext.ShouldBeFalse();
    }

    [Fact]
    public async Task ListAsync_SortByNameDescending_ReturnsLastNameFirst()
    {
        var result = await CreateService().ListAsync(new IngredientListQuery { Sort = IngredientListQuery.SortByName, Desc = true }, Ct);

        result.Items[0].InciName.ShouldBe("Zinc Marisol Oxide");
    }

    [Fact]
    public async Task CreateAsync_NewName_AssignsNextCodeAndAudit()
    {
        var service = CreateService();

        var created = await service.CreateAsync(new CreateIngredientCommand { InciName = "  Aurora Leaf Wax " }, Ct);

        var ingredient = (await service.GetAsync(created.Value, Ct)).Value;
        ingredient.Code.ShouldBe("INCI0025");
        ingredient.InciName.ShouldBe("Aurora Leaf Wax");
        ingredient.IsIncomplete.ShouldBeTrue();
        ingredient.Audit.CreatedBy.ShouldBe("Nadia Ferro");
        ingredient.Audit.CreatedAtUtc.ShouldBe(_now);
    }

    [Fact]
    public async Task CreateAsync_DuplicateNameIgnoringCaseAndSpacing_FailsOnTheNameField()
    {
        var result = await CreateService().CreateAsync(new CreateIngredientCommand { InciName = "polyglyceryl-7  MOONATE" }, Ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Type.ShouldBe(ErrorType.Validation);
        error.Field.ShouldBe(nameof(CreateIngredientCommand.InciName));
        error.Message.ShouldContain("INCI0003");
    }

    [Fact]
    public async Task CreateAsync_RepeatedCasNumber_KeepsItOnce()
    {
        var service = CreateService();

        var created = await service.CreateAsync(
            new CreateIngredientCommand { InciName = "Aurora Leaf Wax", CasNumbers = ["50-00-0", " 50-00-0", ""] }, Ct);

        (await service.GetAsync(created.Value, Ct)).Value.CasNumbers.ShouldBe(["50-00-0"]);
    }

    [Fact]
    public async Task UpdateAsync_OneFieldFilledWithNo_ClearsTheIncompleteFlag()
    {
        var service = CreateService();
        var before = (await service.GetAsync(9, Ct)).Value;
        before.IsIncomplete.ShouldBeTrue();

        var result = await service.UpdateAsync(UpdateFrom(before) with { Pbt = YesNoAnswer.No }, Ct);

        result.IsSuccess.ShouldBeTrue();
        var after = (await service.GetAsync(9, Ct)).Value;
        after.IsIncomplete.ShouldBeFalse();
        after.Audit.ModifiedBy.ShouldBe("Nadia Ferro");
    }

    [Fact]
    public async Task UpdateAsync_SomeoneSavedFirst_FailsWithConflict()
    {
        var service = CreateService();
        var opened = (await service.GetAsync(1, Ct)).Value;
        (await service.UpdateAsync(UpdateFrom(opened) with { Comments = "First save" }, Ct)).IsSuccess.ShouldBeTrue();

        var result = await service.UpdateAsync(UpdateFrom(opened) with { Comments = "Second save" }, Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task DeactivateAsync_IngredientUsedBySamples_FailsAndSaysWhere()
    {
        var result = await CreateService().DeactivateAsync(2, Ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Type.ShouldBe(ErrorType.Conflict);
        error.Message.ShouldContain("SL-0102");
    }

    [Fact]
    public async Task DeactivateAsync_UnusedIngredient_DeactivatesIt()
    {
        var service = CreateService();

        (await service.DeactivateAsync(1, Ct)).IsSuccess.ShouldBeTrue();

        (await service.GetAsync(1, Ct)).Value.IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task GetAsync_UnknownId_FailsWithNotFound()
    {
        var result = await CreateService().GetAsync(999, Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.NotFound);
    }

    private static FakeIngredientService CreateService() =>
        new(new FakeIngredientService.Store(), new StubUser(), new StubClock(), NullLogger<FakeIngredientService>.Instance);

    private static UpdateIngredientCommand UpdateFrom(IngredientDetailsDto i) => new()
    {
        Id = i.Id,
        RowVersion = i.RowVersion,
        InciName = i.InciName,
        ChemicalFamilyId = i.ChemicalFamilyId,
        RegulatoryFunctionId = i.RegulatoryFunctionId,
        CasNumbers = i.CasNumbers,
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
