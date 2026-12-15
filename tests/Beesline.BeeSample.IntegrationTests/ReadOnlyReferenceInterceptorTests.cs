using Beesline.BeeSample.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Beesline.BeeSample.IntegrationTests;

/// <summary>A module can read another module's master data through an *Ref mapping, but never save it.</summary>
public sealed class ReadOnlyReferenceInterceptorTests
{
    [Fact]
    public async Task SaveChanges_AddedReference_ThrowsBeforeTouchingTheDatabase()
    {
        await using var db = new RefContext();
        db.Add(new ThingRef { Id = 1, Name = "Esters" });

        var error = await Should.ThrowAsync<InvalidOperationException>(() => db.SaveChangesAsync(TestContext.Current.CancellationToken));

        error.Message.ShouldContain("ThingRef is read-only master data");
    }

    [Fact]
    public void SaveChanges_ModifiedReference_Throws()
    {
        using var db = new RefContext();
        var thing = new ThingRef { Id = 1, Name = "Esters" };
        db.Attach(thing);
        thing.Name = "Changed";

        Should.Throw<InvalidOperationException>(() => db.SaveChanges());
    }

    private sealed class ThingRef : IReadOnlyReference
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    private sealed class RefContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) => optionsBuilder
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=NeverCreated;Trusted_Connection=True")
            .AddInterceptors(new ReadOnlyReferenceInterceptor());

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<ThingRef>().ToTable("Things", t => t.ExcludeFromMigrations());
    }
}
