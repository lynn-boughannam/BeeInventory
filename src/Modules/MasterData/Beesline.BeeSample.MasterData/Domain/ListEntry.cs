using Beesline.BeeSample.SharedKernel.Domain;

namespace Beesline.BeeSample.MasterData.Domain;

/// <summary>
/// An entry of a reference list (chemical family, regulatory function and, later, supplier, function, physical
/// form, project). Names are 1–100 characters and unique ignoring case and spacing. Entries are deactivated,
/// never deleted (requirements, decision 4), so records that use them keep their history.
/// </summary>
public abstract class ListEntry : Entity
{
    public const int MaxNameLength = 100;

    protected ListEntry(string name)
    {
        Rename(name);
        IsActive = true;
    }

    public string Name { get; private set; } = string.Empty;

    /// <summary>The name without spaces, in upper case. Unique per list, so "Fatty alcohols" and "fatty  Alcohols" clash.</summary>
    public string NameKey { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    /// <summary>Concurrency token (rowversion).</summary>
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>Renaming updates every record that uses the entry, because records store its ID.</summary>
    public void Rename(string name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length is 0 or > MaxNameLength)
        {
            throw new ArgumentException($"A list entry name is 1 to {MaxNameLength} characters.", nameof(name));
        }

        Name = trimmed;
        NameKey = KeyFor(trimmed);
    }

    /// <summary>A deactivated entry stays on existing records but can't be picked for new ones.</summary>
    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;

    /// <summary>The comparison key for a name: no whitespace, upper case.</summary>
    public static string KeyFor(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return string.Concat(name.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
    }
}
