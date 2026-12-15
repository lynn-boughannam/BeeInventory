using Beesline.BeeSample.MasterData.Domain;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>
/// Maintains the reference lists. Entries are deactivated, never deleted (requirements, decision 4), and records
/// store an entry's ID, so a rename shows everywhere at once (decision 3).
/// </summary>
internal sealed class ListEntryService(
    IMasterDataDbContext db,
    IValidator<CreateListEntryCommand> createValidator,
    IValidator<UpdateListEntryCommand> updateValidator,
    ICurrentUser currentUser,
    ILogger<ListEntryService> logger) : IListEntryService
{
    public async Task<PagedResult<ListEntryListItemDto>> ListAsync(ListEntryListQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);

        var rows = Entries(query.SafeList).AsNoTracking();
        rows = query.Status switch
        {
            ListEntryStatusFilter.Inactive => rows.Where(e => !e.IsActive),
            ListEntryStatusFilter.All => rows,
            _ => rows.Where(e => e.IsActive),
        };
        if (query.SearchTerm is { } term)
        {
            rows = rows.Where(e => e.Name.Contains(term));
        }

        var total = await rows.CountAsync(ct);
        var ordered = query.Desc ? rows.OrderByDescending(e => e.Name) : rows.OrderBy(e => e.Name);
        var page = await ordered
            .ThenBy(e => e.Id)
            .Skip(query.Skip)
            .Take(query.SafePageSize)
            .Select(e => new ListEntryListItemDto(e.Id, e.Name, e.IsActive))
            .ToListAsync(ct);

        return new PagedResult<ListEntryListItemDto>(page, total, query.SafePage, query.SafePageSize);
    }

    public async Task<Result<ListEntryDetailsDto>> GetAsync(ReferenceList list, int id, CancellationToken ct)
    {
        var entry = await Entries(list).AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, ct);
        return entry is null
            ? Result<ListEntryDetailsDto>.Failure(NotFound(list))
            : Result<ListEntryDetailsDto>.Success(entry.ToDetailsDto(list));
    }

    public async Task<Result<int>> CreateAsync(CreateListEntryCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var validation = await createValidator.ValidateAsync(command, ct);
        if (!validation.IsValid)
        {
            return Result<int>.Failure(ToErrors(validation));
        }

        if (await FindDuplicateAsync(command.List, command.Name, exceptId: null, ct) is { } duplicate)
        {
            return Result<int>.Failure(duplicate);
        }

        var entry = Add(command.List, command.Name);
        if (await SaveAsync(command.List, command.Name, exceptId: null, ct) is { } error)
        {
            return Result<int>.Failure(error);
        }

        logger.LogInformation(
            "{List} entry {EntryId} created by {UserId}", command.List, entry.Id, currentUser.UserId);
        return Result<int>.Success(entry.Id);
    }

    public async Task<Result> UpdateAsync(UpdateListEntryCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var validation = await updateValidator.ValidateAsync(command, ct);
        if (!validation.IsValid)
        {
            return Result.Failure(ToErrors(validation));
        }

        var entry = await Entries(command.List).SingleOrDefaultAsync(e => e.Id == command.Id, ct);
        if (entry is null)
        {
            return Result.Failure(NotFound(command.List));
        }

        if (!entry.RowVersion.AsSpan().SequenceEqual(command.RowVersion))
        {
            return Result.Failure(Changed(command.List));
        }

        if (await FindDuplicateAsync(command.List, command.Name, command.Id, ct) is { } duplicate)
        {
            return Result.Failure(duplicate);
        }

        db.ExpectRowVersion(entry, command.RowVersion);
        entry.Rename(command.Name);
        if (await SaveAsync(command.List, command.Name, command.Id, ct) is { } error)
        {
            return Result.Failure(error);
        }

        logger.LogInformation("{List} entry {EntryId} renamed by {UserId}", command.List, entry.Id, currentUser.UserId);
        return Result.Success();
    }

    public Task<Result> DeactivateAsync(ReferenceList list, int id, CancellationToken ct) =>
        SetActiveAsync(list, id, isActive: false, ct);

    public Task<Result> ReactivateAsync(ReferenceList list, int id, CancellationToken ct) =>
        SetActiveAsync(list, id, isActive: true, ct);

    private async Task<Result> SetActiveAsync(ReferenceList list, int id, bool isActive, CancellationToken ct)
    {
        var entry = await Entries(list).SingleOrDefaultAsync(e => e.Id == id, ct);
        if (entry is null)
        {
            return Result.Failure(NotFound(list));
        }

        if (isActive)
        {
            entry.Reactivate();
        }
        else
        {
            entry.Deactivate();
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(Changed(list));
        }

        logger.LogInformation(
            "{List} entry {EntryId} {Change} by {UserId}", list, id, isActive ? "reactivated" : "deactivated", currentUser.UserId);
        return Result.Success();
    }

    /// <summary>The list's table. A new list is one more line here and in <see cref="Add"/>.</summary>
    private IQueryable<ListEntry> Entries(ReferenceList list) => list switch
    {
        ReferenceList.ChemicalFamilies => db.ChemicalFamilies,
        ReferenceList.RegulatoryFunctions => db.RegulatoryFunctions,
        ReferenceList.Suppliers => db.Suppliers,
        ReferenceList.Functions => db.Functions,
        ReferenceList.PhysicalForms => db.PhysicalForms,
        ReferenceList.Projects => db.Projects,
        _ => throw new ArgumentOutOfRangeException(nameof(list), list, "Unknown reference list."),
    };

    private ListEntry Add(ReferenceList list, string name) => list switch
    {
        ReferenceList.ChemicalFamilies => db.ChemicalFamilies.Add(new ChemicalFamily(name)).Entity,
        ReferenceList.RegulatoryFunctions => db.RegulatoryFunctions.Add(new RegulatoryFunction(name)).Entity,
        ReferenceList.Suppliers => db.Suppliers.Add(new Supplier(name)).Entity,
        ReferenceList.Functions => db.Functions.Add(new Function(name)).Entity,
        ReferenceList.PhysicalForms => db.PhysicalForms.Add(new PhysicalForm(name)).Entity,
        ReferenceList.Projects => db.Projects.Add(new Project(name)).Entity,
        _ => throw new ArgumentOutOfRangeException(nameof(list), list, "Unknown reference list."),
    };

    /// <summary>
    /// Saves. Someone else's save in between gives "changed"; a name taken in between (the unique index) gives the
    /// duplicate message. Returns null on success.
    /// </summary>
    private async Task<Error?> SaveAsync(ReferenceList list, string name, int? exceptId, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Changed(list);
        }
        catch (DbUpdateException)
        {
            if (await FindDuplicateAsync(list, name, exceptId, ct) is { } duplicate)
            {
                return duplicate;
            }

            throw;
        }
    }

    /// <summary>Names are unique per list, ignoring case and spacing. The message says where the existing entry is.</summary>
    private async Task<Error?> FindDuplicateAsync(ReferenceList list, string name, int? exceptId, CancellationToken ct)
    {
        var key = ListEntry.KeyFor(name.Trim());
        var duplicate = await Entries(list)
            .AsNoTracking()
            .Where(e => e.NameKey == key && e.Id != exceptId)
            .Select(e => new { e.Name, e.IsActive })
            .FirstOrDefaultAsync(ct);

        if (duplicate is null)
        {
            return null;
        }

        var message = duplicate.IsActive
            ? $"{duplicate.Name} is already in {list.Title().ToLowerInvariant()}."
            : $"{duplicate.Name} is already in {list.Title().ToLowerInvariant()}, deactivated. Reactivate it instead of adding it again.";
        return Error.Validation("MasterData.DuplicateName", message, nameof(CreateListEntryCommand.Name));
    }

    private static IEnumerable<Error> ToErrors(FluentValidation.Results.ValidationResult validation) =>
        validation.Errors.Select(e => Error.Validation($"MasterData.{e.ErrorCode}", e.ErrorMessage, e.PropertyName));

    private static Error NotFound(ReferenceList list) => Error.NotFound(
        "MasterData.NotFound",
        $"This {list.Entry()} doesn't exist. Go back to the list and search for it.");

    private static Error Changed(ReferenceList list) => Error.Conflict(
        "MasterData.Changed",
        $"Someone else saved this {list.Entry()} after you opened it. Reload the page to see their change, then make yours again.");
}
