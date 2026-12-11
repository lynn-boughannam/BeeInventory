using Beesline.BeeSample.SharedKernel.Auditing;
using Beesline.BeeSample.SharedKernel.Domain;
using Beesline.BeeSample.SharedKernel.Security;
using Beesline.BeeSample.SharedKernel.Time;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.IntegrationTests;

/// <summary>
/// The audit interceptor against a real SQL Server (LocalDB). Each run creates a throwaway database and drops it.
/// </summary>
public sealed class AuditInterceptorTests
{
    private static readonly DateTime _createdAt = new(2026, 10, 28, 9, 15, 0, DateTimeKind.Utc);
    private static readonly DateTime _modifiedAt = new(2026, 11, 2, 14, 30, 0, DateTimeKind.Utc);

    private readonly FakeCurrentUser _user = new() { UserId = "creator-oid" };
    private readonly FakeClock _clock = new() { UtcNow = _createdAt };
    private readonly string _connectionString = LocalDatabase.ForTemporaryDatabase("BeeSample_AuditTests");

    [Fact]
    public async Task SaveChanges_AddThenModify_FillsAuditFieldsAndKeepsCreatedValues()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync(ct);
        try
        {
            var item = new AuditedItem("First");
            context.Items.Add(item);
            await context.SaveChangesAsync(ct);

            _user.UserId = "editor-oid";
            _clock.UtcNow = _modifiedAt;
            item.Rename("Second");
            await context.SaveChangesAsync(ct);

            await using var verify = CreateContext();
            var stored = await verify.Items.SingleAsync(ct);
            stored.Name.ShouldBe("Second");
            stored.CreatedAtUtc.ShouldBe(_createdAt);
            stored.CreatedBy.ShouldBe("creator-oid");
            stored.ModifiedAtUtc.ShouldBe(_modifiedAt);
            stored.ModifiedBy.ShouldBe("editor-oid");
        }
        finally
        {
            await context.Database.EnsureDeletedAsync(ct);
        }
    }

    [Fact]
    public async Task SaveChanges_NoSignedInUser_RecordsSystemUser()
    {
        var ct = TestContext.Current.CancellationToken;
        _user.UserId = null;
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync(ct);
        try
        {
            context.Items.Add(new AuditedItem("Background"));
            await context.SaveChangesAsync(ct);

            await using var verify = CreateContext();
            var stored = await verify.Items.SingleAsync(ct);
            stored.CreatedBy.ShouldBe(AuditSaveChangesInterceptor.SystemUser);
            stored.ModifiedAtUtc.ShouldBeNull();
            stored.ModifiedBy.ShouldBeNull();
        }
        finally
        {
            await context.Database.EnsureDeletedAsync(ct);
        }
    }

    private AuditTestDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AuditTestDbContext>()
            .UseSqlServer(_connectionString)
            .AddInterceptors(new AuditSaveChangesInterceptor(_user, _clock))
            .Options;
        return new AuditTestDbContext(options);
    }

    private sealed class AuditedItem : Entity
    {
        public AuditedItem(string name)
        {
            Name = name;
        }

        public string Name { get; private set; }

        public void Rename(string name) => Name = name;
    }

    private sealed class AuditTestDbContext(DbContextOptions<AuditTestDbContext> options) : DbContext(options)
    {
        public DbSet<AuditedItem> Items => Set<AuditedItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AuditedItem>(item =>
            {
                item.ToTable("AuditedItems");
                item.Property(x => x.Name).HasMaxLength(50);
                item.Property(x => x.CreatedBy).HasMaxLength(100);
                item.Property(x => x.ModifiedBy).HasMaxLength(100);
            });
        }
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public bool IsAuthenticated => UserId is not null;

        public string? UserId { get; set; }

        public string? DisplayName => UserId;
    }

    private sealed class FakeClock : IClock
    {
        public DateTime UtcNow { get; set; }
    }
}
