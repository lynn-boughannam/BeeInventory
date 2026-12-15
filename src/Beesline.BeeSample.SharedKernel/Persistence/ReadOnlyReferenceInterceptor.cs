using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Beesline.BeeSample.SharedKernel.Persistence;

/// <summary>
/// Throws when a save would add, change or delete an <see cref="IReadOnlyReference"/>. Master data is changed
/// only by its owning module (ARCHITECTURE §5). Registered on every module DbContext.
/// </summary>
public sealed class ReadOnlyReferenceInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Check(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        Check(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Check(DbContext? context)
    {
        var written = context?.ChangeTracker.Entries()
            .FirstOrDefault(e => e.Entity is IReadOnlyReference
                && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
        if (written is not null)
        {
            throw new InvalidOperationException(
                $"{written.Entity.GetType().Name} is read-only master data owned by another module. Change it through that module's service.");
        }
    }
}
