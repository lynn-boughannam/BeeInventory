using Beesline.BeeSample.MasterData.Domain;
using Beesline.BeeSample.MasterData.Infrastructure;
using Beesline.BeeSample.SharedKernel.Auditing;
using Beesline.BeeSample.SharedKernel.Persistence;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.IntegrationTests;

/// <summary>
/// The MasterData migration against a real SQL Server (LocalDB): a throwaway database is migrated, used and dropped.
/// </summary>
public sealed class MasterDataDatabaseTests : IAsyncLifetime
{
    private readonly string _connectionString = LocalDatabase.ForTemporaryDatabase("BeeSample_MasterDataTests");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task Migrate_CreatesTablesInMasterDataSchemaWithItsOwnHistoryTable()
    {
        await using var db = CreateContext();

        var tables = await db.Database
            .SqlQuery<string>($"SELECT TABLE_SCHEMA + '.' + TABLE_NAME AS [Value] FROM INFORMATION_SCHEMA.TABLES")
            .ToListAsync(Ct);

        tables.ShouldContain("masterdata.ChemicalFamilies");
        tables.ShouldContain("masterdata.RegulatoryFunctions");
        tables.ShouldContain("masterdata.Suppliers");
        tables.ShouldContain("masterdata.Functions");
        tables.ShouldContain("masterdata.PhysicalForms");
        tables.ShouldContain("masterdata.Projects");
        tables.ShouldContain("masterdata.__EFMigrationsHistory");
    }

    [Fact]
    public async Task SaveChanges_SameNameDifferentCaseAndSpacing_IsRefusedByTheDatabase()
    {
        await using var db = CreateContext();
        db.ChemicalFamilies.Add(new ChemicalFamily("Fatty alcohols"));
        await db.SaveChangesAsync(Ct);

        db.ChemicalFamilies.Add(new ChemicalFamily("fatty  ALCOHOLS"));

        await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task SaveChanges_NewEntry_FillsAuditFieldsAndRowVersion()
    {
        await using var db = CreateContext();
        db.RegulatoryFunctions.Add(new RegulatoryFunction("Emollient"));
        await db.SaveChangesAsync(Ct);

        await using var verify = CreateContext();
        var stored = await verify.RegulatoryFunctions.SingleAsync(Ct);
        stored.CreatedBy.ShouldBe("test-oid");
        stored.RowVersion.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task SampleData_EmptyDatabaseThenAgain_AddsListsOnceOnly()
    {
        await using var db = CreateContext();
        var sampleData = new MasterDataSampleData(db);

        var first = await sampleData.AddAsync(Ct);
        var second = await sampleData.AddAsync(Ct);

        first.ShouldContain("added 10 chemical families");
        second.ShouldContain("nothing added");
        (await db.ChemicalFamilies.CountAsync(Ct)).ShouldBe(10);
        (await db.Suppliers.CountAsync(Ct)).ShouldBe(MasterDataSampleData.Suppliers.Count);
    }

    [Fact]
    public async Task SampleData_OnlySomeListsFilled_FillsTheEmptyListsOnly()
    {
        await using var db = CreateContext();
        db.ChemicalFamilies.Add(new ChemicalFamily("Invented family"));
        await db.SaveChangesAsync(Ct);

        var result = await new MasterDataSampleData(db).AddAsync(Ct);

        result.ShouldNotContain("chemical families");
        result.ShouldContain("projects");
        (await db.ChemicalFamilies.CountAsync(Ct)).ShouldBe(1);
        (await db.Projects.CountAsync(Ct)).ShouldBe(MasterDataSampleData.Projects.Count);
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
