using Beesline.BeeSample.SharedKernel.Auditing;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Beesline.BeeSample.SharedKernel.Persistence;

/// <summary>Column sizes of the <see cref="IAuditable"/> fields, the same in every table.</summary>
public static class AuditColumns
{
    /// <summary>Entra ID object IDs are 36 characters; "system" for background work.</summary>
    public const int UserMaxLength = 100;

    public static EntityTypeBuilder<T> HasAuditColumns<T>(this EntityTypeBuilder<T> builder)
        where T : class, IAuditable
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Property(e => e.CreatedBy).HasMaxLength(UserMaxLength).IsRequired();
        builder.Property(e => e.ModifiedBy).HasMaxLength(UserMaxLength);
        return builder;
    }
}
