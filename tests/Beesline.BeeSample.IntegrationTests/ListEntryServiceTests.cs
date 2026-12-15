using Beesline.BeeSample.MasterData.Application.ReferenceLists;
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
/// The Reference Lists service against a real SQL Server (LocalDB): a throwaway database is migrated, used and dropped.
/// Entries are invented names.
/// </summary>
public sealed class ListEntryServiceTests : IAsyncLifetime
{
    private readonly string _connectionString = LocalDatabase.ForTemporaryDatabase("BeeSample_ListEntryTests");
    private readonly List<MasterDataDbContext> _contexts = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var context in _contexts)
        {
            await context.DisposeAsync();
        }

        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task Create_NewName_IsStoredTrimmedInThatListOnly()
    {
        var service = CreateService();

        var id = (await service.CreateAsync(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, "  Invented esters "), Ct)).Value;

        var entry = (await service.GetAsync(ReferenceList.ChemicalFamilies, id, Ct)).Value;
        entry.Name.ShouldBe("Invented esters");
        entry.IsActive.ShouldBeTrue();
        (await service.GetAsync(ReferenceList.RegulatoryFunctions, id, Ct)).Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Create_SameNameOtherCaseAndSpacing_IsRefusedWithTheReason()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateListEntryCommand(ReferenceList.RegulatoryFunctions, "Invented function"), Ct);

        var result = await service.CreateAsync(new CreateListEntryCommand(ReferenceList.RegulatoryFunctions, "invented   FUNCTION"), Ct);

        var error = result.Errors.ShouldHaveSingleItem();
        error.Message.ShouldBe("Invented function is already in regulatory functions.");
        error.Field.ShouldBe("Name");
    }

    [Theory]
    [InlineData(ReferenceList.Suppliers, "suppliers")]
    [InlineData(ReferenceList.Functions, "functions")]
    [InlineData(ReferenceList.PhysicalForms, "physical forms")]
    [InlineData(ReferenceList.Projects, "projects")]
    public async Task Create_InEachSampleList_StoresItAndRefusesADuplicate(ReferenceList list, string title)
    {
        var service = CreateService();

        var id = (await service.CreateAsync(new CreateListEntryCommand(list, "Invented entry"), Ct)).Value;
        var duplicate = await CreateService().CreateAsync(new CreateListEntryCommand(list, "INVENTED entry"), Ct);

        (await CreateService().GetAsync(list, id, Ct)).Value.Name.ShouldBe("Invented entry");
        duplicate.Errors.ShouldHaveSingleItem().Message.ShouldBe($"Invented entry is already in {title}.");
    }

    [Fact]
    public async Task Create_SameNameInTheOtherList_IsAllowed()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, "Invented shared name"), Ct);

        var result = await service.CreateAsync(new CreateListEntryCommand(ReferenceList.RegulatoryFunctions, "Invented shared name"), Ct);

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Create_NameOfADeactivatedEntry_SuggestsReactivatingIt()
    {
        var service = CreateService();
        var id = (await service.CreateAsync(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, "Invented old family"), Ct)).Value;
        await service.DeactivateAsync(ReferenceList.ChemicalFamilies, id, Ct);

        var result = await service.CreateAsync(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, "Invented old family"), Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("deactivated. Reactivate it");
    }

    [Fact]
    public async Task Create_BlankName_IsRefusedBeforeTheDatabase()
    {
        var result = await CreateService().CreateAsync(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, " "), Ct);

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("Enter a name.");
    }

    [Fact]
    public async Task Update_NewName_Renames()
    {
        var service = CreateService();
        var id = (await service.CreateAsync(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, "Invented typo"), Ct)).Value;
        var opened = (await service.GetAsync(ReferenceList.ChemicalFamilies, id, Ct)).Value;

        var result = await CreateService().UpdateAsync(
            new UpdateListEntryCommand(ReferenceList.ChemicalFamilies, id, "Invented fixed", opened.RowVersion), Ct);

        result.IsSuccess.ShouldBeTrue();
        (await CreateService().GetAsync(ReferenceList.ChemicalFamilies, id, Ct)).Value.Name.ShouldBe("Invented fixed");
    }

    [Fact]
    public async Task Update_SameNameDifferentCase_IsAllowedForTheEntryItself()
    {
        var service = CreateService();
        var id = (await service.CreateAsync(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, "invented silicones"), Ct)).Value;
        var opened = (await service.GetAsync(ReferenceList.ChemicalFamilies, id, Ct)).Value;

        var result = await CreateService().UpdateAsync(
            new UpdateListEntryCommand(ReferenceList.ChemicalFamilies, id, "Invented Silicones", opened.RowVersion), Ct);

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Update_AfterSomeoneElseSaved_IsRefusedAsChanged()
    {
        var service = CreateService();
        var id = (await service.CreateAsync(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, "Invented first"), Ct)).Value;
        var opened = (await service.GetAsync(ReferenceList.ChemicalFamilies, id, Ct)).Value;
        await CreateService().UpdateAsync(new UpdateListEntryCommand(ReferenceList.ChemicalFamilies, id, "Invented second", opened.RowVersion), Ct);

        var result = await CreateService().UpdateAsync(
            new UpdateListEntryCommand(ReferenceList.ChemicalFamilies, id, "Invented third", opened.RowVersion), Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task List_StatusFilter_ShowsActiveByDefaultInactiveOrAll()
    {
        var service = CreateService();
        await service.CreateAsync(new CreateListEntryCommand(ReferenceList.RegulatoryFunctions, "Invented active"), Ct);
        var oldId = (await service.CreateAsync(new CreateListEntryCommand(ReferenceList.RegulatoryFunctions, "Invented retired"), Ct)).Value;
        await service.DeactivateAsync(ReferenceList.RegulatoryFunctions, oldId, Ct);

        var active = await CreateService().ListAsync(new ListEntryListQuery { List = ReferenceList.RegulatoryFunctions }, Ct);
        var inactive = await CreateService().ListAsync(
            new ListEntryListQuery { List = ReferenceList.RegulatoryFunctions, Status = ListEntryStatusFilter.Inactive }, Ct);
        var all = await CreateService().ListAsync(
            new ListEntryListQuery { List = ReferenceList.RegulatoryFunctions, Status = ListEntryStatusFilter.All }, Ct);

        active.Items.Select(e => e.Name).ShouldBe(["Invented active"]);
        inactive.Items.Select(e => e.Name).ShouldBe(["Invented retired"]);
        all.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task Reactivate_DeactivatedEntry_IsActiveAgain()
    {
        var service = CreateService();
        var id = (await service.CreateAsync(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, "Invented comeback"), Ct)).Value;
        await service.DeactivateAsync(ReferenceList.ChemicalFamilies, id, Ct);

        var result = await CreateService().ReactivateAsync(ReferenceList.ChemicalFamilies, id, Ct);

        result.IsSuccess.ShouldBeTrue();
        (await CreateService().GetAsync(ReferenceList.ChemicalFamilies, id, Ct)).Value.IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task Deactivate_UnknownEntry_IsNotFound()
    {
        var result = await CreateService().DeactivateAsync(ReferenceList.ChemicalFamilies, 999_999, Ct);

        result.Errors.ShouldHaveSingleItem().Type.ShouldBe(ErrorType.NotFound);
    }

    /// <summary>A service on its own context, like one web request.</summary>
    private ListEntryService CreateService()
    {
        var db = CreateContext();
        _contexts.Add(db);
        return new ListEntryService(
            db,
            new CreateListEntryCommandValidator(),
            new UpdateListEntryCommandValidator(),
            new TestUser(),
            NullLogger<ListEntryService>.Instance);
    }

    private MasterDataDbContext CreateContext() => new(new DbContextOptionsBuilder<MasterDataDbContext>()
        .UseSqlServer(_connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", MasterDataDbContext.Schema))
        .AddInterceptors(new AuditSaveChangesInterceptor(new TestUser(), new SystemClock()), new ReadOnlyReferenceInterceptor())
        .Options);

    private sealed class TestUser : ICurrentUser
    {
        public bool IsAuthenticated => true;

        public string? UserId => "test-oid";

        public string? DisplayName => "Test user";
    }
}
