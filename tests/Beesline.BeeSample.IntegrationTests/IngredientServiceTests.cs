using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.Ingredients.Domain;
using Beesline.BeeSample.Ingredients.Infrastructure;
using Beesline.BeeSample.MasterData.Domain;
using Beesline.BeeSample.MasterData.Infrastructure;
using Beesline.BeeSample.SharedKernel.Auditing;
using Beesline.BeeSample.SharedKernel.Persistence;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Beesline.BeeSample.IntegrationTests;

/// <summary>
/// The Stage B Ingredient service against a real SQL Server (LocalDB): a throwaway database gets the MasterData
/// and Ingredients migrations (master data first, as in a deployment), is used and dropped. It lives here rather
/// than in Ingredients.Tests because it needs the database (FEATURE_STANDARD §2 names it IngredientServiceTests).
/// </summary>
public sealed class IngredientServiceTests : IAsyncLifetime
{
    private readonly string _connectionString = LocalDatabase.ForTemporaryDatabase("BeeSample_IngredientTests");
    private int _esters;
    private int _glycols;
    private int _retiredFamily;
    private int _emollient;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await using var masterData = CreateMasterDataContext();
        await masterData.Database.MigrateAsync(Ct);
        await using (var ingredients = CreateContext())
        {
            await ingredients.Database.MigrateAsync(Ct);
        }

        var esters = new ChemicalFamily("Esters");
        var glycols = new ChemicalFamily("Glycols");
        var retired = new ChemicalFamily("Retired family");
        var emollient = new RegulatoryFunction("Emollient");
        masterData.AddRange(esters, glycols, retired, emollient);
        await masterData.SaveChangesAsync(Ct);
        retired.Deactivate();
        await masterData.SaveChangesAsync(Ct);

        (_esters, _glycols, _retiredFamily, _emollient) = (esters.Id, glycols.Id, retired.Id, emollient.Id);
    }

    public async ValueTask DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task Migrate_CreatesTemporalTablesInIngredientsSchemaWithItsOwnHistoryTable()
    {
        await using var db = CreateContext();

        var tables = await db.Database
            .SqlQuery<string>($"SELECT TABLE_SCHEMA + '.' + TABLE_NAME AS [Value] FROM INFORMATION_SCHEMA.TABLES")
            .ToListAsync(Ct);

        tables.ShouldContain("ingredients.Ingredients");
        tables.ShouldContain("ingredients.IngredientsHistory");
        tables.ShouldContain("ingredients.IngredientCasNumbers");
        tables.ShouldContain("ingredients.IngredientCasNumbersHistory");
        tables.ShouldContain("ingredients.__EFMigrationsHistory");
    }

    [Fact]
    public async Task CreateAsync_TwoIngredients_GetsNextCodesInOrder()
    {
        var first = await CreateAsync(new CreateIngredientCommand { InciName = "Lunaria Seed Ester" });
        var second = await CreateAsync(new CreateIngredientCommand { InciName = "Caprylyl Glacierate" });

        (await GetAsync(first)).Code.ShouldBe("INCI0001");
        (await GetAsync(second)).Code.ShouldBe("INCI0002");
    }

    [Fact]
    public async Task CreateAsync_AllFields_StoresThemWithListNamesCasNumbersAndAudit()
    {
        var id = await CreateAsync(new CreateIngredientCommand
        {
            InciName = "  Lunaria Seed Ester ",
            ChemicalFamilyId = _esters,
            RegulatoryFunctionId = _emollient,
            MolecularWeight = 172.2646m,
            CasNumbers = ["9901-17-1", "9901-17-1", "9902-24-2"],
            Cmr = DossierAnswer.NotAvailable,
            BeeslineRating = 4,
        });

        var details = await GetAsync(id);

        details.InciName.ShouldBe("Lunaria Seed Ester");
        details.ChemicalFamily.ShouldBe("Esters");
        details.RegulatoryFunction.ShouldBe("Emollient");
        details.MolecularWeight.ShouldBe(172.2646m);
        details.CasNumbers.ShouldBe(["9901-17-1", "9902-24-2"]);
        details.Cmr.ShouldBe(DossierAnswer.NotAvailable);
        details.IsIncomplete.ShouldBeFalse();
        details.IsActive.ShouldBeTrue();
        details.Audit.CreatedBy.ShouldBe(TestUser.Oid);
        details.RowVersion.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task CreateAsync_SameNameDifferentCaseAndSpacing_IsRefusedAndPointsToTheExistingIngredient()
    {
        await CreateAsync(new CreateIngredientCommand { InciName = "Cetearyl Amberol" });

        var result = await CreateService().CreateAsync(new CreateIngredientCommand { InciName = "cetearyl   AMBEROL" }, Ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Code.ShouldBe("Ingredients.DuplicateName");
        error.Field.ShouldBe(nameof(IngredientFields.InciName));
        error.Message.ShouldContain("INCI0001");
    }

    [Fact]
    public async Task CreateAsync_InvalidFields_ReturnsEveryErrorOnItsField()
    {
        var result = await CreateService().CreateAsync(
            new CreateIngredientCommand { InciName = " ", CasNumbers = ["not-a-cas"], YukaRating = 9 }, Ct);

        result.IsFailure.ShouldBeTrue();
        result.Errors.Select(e => e.Field).ShouldBe(
            [nameof(IngredientFields.InciName), nameof(IngredientFields.CasNumbers), nameof(IngredientFields.YukaRating)],
            ignoreOrder: true);
        result.Errors.ShouldAllBe(e => e.Type == ErrorType.Validation);
    }

    [Fact]
    public async Task CreateAsync_DeactivatedChemicalFamily_IsRefused()
    {
        var result = await CreateService().CreateAsync(
            new CreateIngredientCommand { InciName = "Velutine Glycol", ChemicalFamilyId = _retiredFamily }, Ct);

        result.Errors.ShouldHaveSingleItem().Code.ShouldBe("Ingredients.UnknownChemicalFamily");
    }

    [Fact]
    public async Task UpdateAsync_KeepsAChemicalFamilyDeactivatedSince()
    {
        var id = await InsertWithFamilyAsync("Velutine Glycol", _retiredFamily);
        var details = await GetAsync(id);

        var result = await CreateService().UpdateAsync(ToUpdate(details) with { Comments = "Invented comment" }, Ct);

        result.IsSuccess.ShouldBeTrue();
        (await GetAsync(id)).ChemicalFamilyId.ShouldBe(_retiredFamily);
    }

    [Fact]
    public async Task UpdateAsync_StaleRowVersion_ReportsSomeoneElseSaved()
    {
        var id = await CreateAsync(new CreateIngredientCommand { InciName = "Opaline Silica" });
        var openedByMe = await GetAsync(id);
        (await CreateService().UpdateAsync(ToUpdate(openedByMe) with { EuAnnex = "III" }, Ct)).IsSuccess.ShouldBeTrue();

        var result = await CreateService().UpdateAsync(ToUpdate(openedByMe) with { EuAnnex = "V" }, Ct);

        result.Errors.ShouldHaveSingleItem().Code.ShouldBe("Ingredients.Changed");
        (await GetAsync(id)).EuAnnex.ShouldBe("III");
    }

    [Fact]
    public async Task UpdateAsync_OnlyCasNumbersChanged_SavesThemAuditsAndKeepsHistory()
    {
        var id = await CreateAsync(new CreateIngredientCommand { InciName = "Opaline Silica", CasNumbers = ["9901-17-1"] });
        var before = await GetAsync(id);

        var result = await CreateService().UpdateAsync(ToUpdate(before) with { CasNumbers = ["9902-24-2"] }, Ct);

        result.IsSuccess.ShouldBeTrue();
        var after = await GetAsync(id);
        after.CasNumbers.ShouldBe(["9902-24-2"]);
        after.Audit.ModifiedBy.ShouldBe(TestUser.Oid);
        after.RowVersion.ShouldNotBe(before.RowVersion);

        await using var db = CreateContext();
        var history = await db.Ingredients.TemporalAll().Where(i => i.Id == id).CountAsync(Ct);
        history.ShouldBe(2);
    }

    [Fact]
    public async Task UpdateAsync_NameOfAnotherIngredient_IsRefused()
    {
        await CreateAsync(new CreateIngredientCommand { InciName = "Cinder Clay" });
        var id = await CreateAsync(new CreateIngredientCommand { InciName = "Lilac Bud Glyceride" });

        var result = await CreateService().UpdateAsync(ToUpdate(await GetAsync(id)) with { InciName = "CINDER clay" }, Ct);

        result.Errors.ShouldHaveSingleItem().Code.ShouldBe("Ingredients.DuplicateName");
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ReportsNotFound()
    {
        var result = await CreateService().UpdateAsync(new UpdateIngredientCommand { Id = 999, RowVersion = [1], InciName = "X" }, Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task ListAsync_FiltersSearchSortAndPaging_WorkOnTheDatabase()
    {
        await CreateAsync(new CreateIngredientCommand { InciName = "Lunaria Seed Ester", ChemicalFamilyId = _esters, CasNumbers = ["9901-17-1"], YukaRating = 3 });
        await CreateAsync(new CreateIngredientCommand { InciName = "Velutine Glycol", ChemicalFamilyId = _glycols });
        var inactive = await CreateAsync(new CreateIngredientCommand { InciName = "Cinder Clay", Pbt = YesNoAnswer.No });
        (await CreateService().DeactivateAsync(inactive, Ct)).IsSuccess.ShouldBeTrue();
        var service = CreateService();

        var active = await service.ListAsync(new IngredientListQuery(), Ct);
        active.TotalCount.ShouldBe(2);
        active.Items.Select(i => i.Code).ShouldBe(["INCI0001", "INCI0002"]);

        (await service.ListAsync(new IngredientListQuery { Status = IngredientStatusFilter.Inactive }, Ct))
            .Items.ShouldHaveSingleItem().InciName.ShouldBe("Cinder Clay");
        (await service.ListAsync(new IngredientListQuery { Status = IngredientStatusFilter.All }, Ct)).TotalCount.ShouldBe(3);
        (await service.ListAsync(new IngredientListQuery { IncompleteOnly = true }, Ct))
            .Items.ShouldHaveSingleItem().InciName.ShouldBe("Velutine Glycol");

        (await service.ListAsync(new IngredientListQuery { Search = "17-1" }, Ct))
            .Items.ShouldHaveSingleItem().CasNumbers.ShouldBe(["9901-17-1"]);
        (await service.ListAsync(new IngredientListQuery { Search = "glycol" }, Ct))
            .Items.ShouldHaveSingleItem().ChemicalFamily.ShouldBe("Glycols");
        (await service.ListAsync(new IngredientListQuery { Search = "inci0001" }, Ct))
            .Items.ShouldHaveSingleItem().InciName.ShouldBe("Lunaria Seed Ester");

        var byFamilyDesc = await service.ListAsync(new IngredientListQuery { Sort = IngredientListQuery.SortByFamily, Desc = true }, Ct);
        byFamilyDesc.Items.Select(i => i.ChemicalFamily).ShouldBe(["Glycols", "Esters"]);

        var secondPage = await service.ListAsync(new IngredientListQuery { PageSize = 1, Page = 2 }, Ct);
        secondPage.TotalCount.ShouldBe(2);
        secondPage.Items.ShouldHaveSingleItem().Code.ShouldBe("INCI0002");
    }

    [Fact]
    public async Task DeactivateThenReactivate_ChangesWhatTheDefaultListShows()
    {
        var id = await CreateAsync(new CreateIngredientCommand { InciName = "Cinder Clay" });
        var service = CreateService();

        (await service.DeactivateAsync(id, Ct)).IsSuccess.ShouldBeTrue();
        (await service.ListAsync(new IngredientListQuery(), Ct)).TotalCount.ShouldBe(0);

        (await CreateService().ReactivateAsync(id, Ct)).IsSuccess.ShouldBeTrue();
        (await CreateService().ListAsync(new IngredientListQuery(), Ct)).TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task GetLookupsAsync_ActiveEntriesByName_PlusTheRecordsOwnDeactivatedOne()
    {
        var service = CreateService();

        var plain = await service.GetLookupsAsync(null, null, Ct);
        plain.ChemicalFamilies.Select(f => f.Name).ShouldBe(["Esters", "Glycols"]);

        var keeping = await service.GetLookupsAsync(_retiredFamily, null, Ct);
        keeping.ChemicalFamilies.Select(f => f.Name).ShouldBe(["Esters", "Glycols", "Retired family (inactive)"]);
        keeping.RegulatoryFunctions.ShouldHaveSingleItem().Name.ShouldBe("Emollient");
    }

    [Fact]
    public async Task SaveChanges_ChangedChemicalFamilyRef_IsRefused()
    {
        await using var db = CreateContext();
        var family = await db.Set<Beesline.BeeSample.Ingredients.Infrastructure.References.ChemicalFamilyRef>().FirstAsync(Ct);
        db.Entry(family).Property(f => f.Name).CurrentValue = "Renamed by Ingredients";

        await Should.ThrowAsync<InvalidOperationException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task SampleData_AfterMasterData_AddsThePrototypeIngredientsOnce()
    {
        await using (var masterData = CreateMasterDataContext())
        {
            masterData.ChemicalFamilies.RemoveRange(masterData.ChemicalFamilies);
            masterData.RegulatoryFunctions.RemoveRange(masterData.RegulatoryFunctions);
            await masterData.SaveChangesAsync(Ct);
            (await new MasterDataSampleData(masterData).AddAsync(Ct)).ShouldContain("added");
        }

        await using var db = CreateContext();
        var sampleData = new IngredientsSampleData(db);

        var first = await sampleData.AddAsync(Ct);
        var second = await sampleData.AddAsync(Ct);

        first.ShouldBe("Ingredients: added 24 ingredients.");
        second.ShouldContain("nothing added");
        var list = await CreateService().ListAsync(new IngredientListQuery { Status = IngredientStatusFilter.All, PageSize = 100 }, Ct);
        list.TotalCount.ShouldBe(24);
        list.Items[0].InciName.ShouldBe("Lunaria Seed Ester");
        list.Items[0].ChemicalFamily.ShouldBe("Aromatic esters");
        list.Items.Count(i => !i.IsActive).ShouldBe(2);
        list.Items.Count(i => i.IsIncomplete).ShouldBe(4);
    }

    private static UpdateIngredientCommand ToUpdate(IngredientDetailsDto d) => new()
    {
        Id = d.Id,
        RowVersion = d.RowVersion,
        InciName = d.InciName,
        ChemicalFamilyId = d.ChemicalFamilyId,
        RegulatoryFunctionId = d.RegulatoryFunctionId,
        MolecularFormula = d.MolecularFormula,
        MolecularWeight = d.MolecularWeight,
        CasNumbers = d.CasNumbers,
        EuRegulation = d.EuRegulation,
        EuAnnex = d.EuAnnex,
        Restriction = d.Restriction,
        EuOpinion = d.EuOpinion,
        ChinaListed = d.ChinaListed,
        EndocrineDisruptor = d.EndocrineDisruptor,
        Cmr = d.Cmr,
        DermalAbsorption = d.DermalAbsorption,
        Noael = d.Noael,
        Biodegradability = d.Biodegradability,
        Pbt = d.Pbt,
        AquaticToxicity = d.AquaticToxicity,
        HazardStatements = d.HazardStatements,
        YukaRating = d.YukaRating,
        InciBeautyRating = d.InciBeautyRating,
        BeeslineRating = d.BeeslineRating,
        Comments = d.Comments,
    };

    /// <summary>Stores an ingredient whose family is deactivated, as if the family was retired after it was picked.</summary>
    private async Task<int> InsertWithFamilyAsync(string name, int familyId)
    {
        await using var db = CreateContext();
        var ingredient = new Ingredient(name, familyId, null, new IngredientFacts(), []);
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync(Ct);
        return ingredient.Id;
    }

    private async Task<int> CreateAsync(CreateIngredientCommand command)
    {
        var result = await CreateService().CreateAsync(command, Ct);
        result.IsSuccess.ShouldBeTrue(string.Join("; ", result.Errors.Select(e => e.Message)));
        return result.Value;
    }

    private async Task<IngredientDetailsDto> GetAsync(int id)
    {
        var result = await CreateService().GetAsync(id, Ct);
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    /// <summary>A new context per call, like a new web request.</summary>
    private IngredientService CreateService() => new(
        CreateContext(),
        new CreateIngredientCommandValidator(),
        new UpdateIngredientCommandValidator(),
        new TestUser(),
        NullLogger<IngredientService>.Instance);

    private IngredientsDbContext CreateContext() => new(new DbContextOptionsBuilder<IngredientsDbContext>()
        .UseSqlServer(_connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", IngredientsDbContext.Schema))
        .AddInterceptors(new AuditSaveChangesInterceptor(new TestUser(), new SystemClock()), new ReadOnlyReferenceInterceptor())
        .Options);

    private MasterDataDbContext CreateMasterDataContext() => new(new DbContextOptionsBuilder<MasterDataDbContext>()
        .UseSqlServer(_connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", MasterDataDbContext.Schema))
        .AddInterceptors(new AuditSaveChangesInterceptor(new TestUser(), new SystemClock()), new ReadOnlyReferenceInterceptor())
        .Options);

    private sealed class TestUser : ICurrentUser
    {
        public const string Oid = "test-oid";

        public bool IsAuthenticated => true;

        public string? UserId => Oid;

        public string? DisplayName => "Test user";
    }
}
