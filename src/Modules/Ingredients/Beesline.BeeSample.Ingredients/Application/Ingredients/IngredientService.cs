using Beesline.BeeSample.Ingredients.Domain;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.SharedKernel.Results;
using Beesline.BeeSample.SharedKernel.Security;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>
/// Stage B (FEATURE_STANDARD §7): the Ingredient List in the <c>ingredients</c> schema. Chemical families and
/// regulatory functions are read from MasterData and never written.
/// </summary>
/// <remarks>
/// "Used in" is empty and the in-use check of rule 7 has nothing to check until the Samples and Orders modules
/// exist; they will report usage through their .Contracts.
/// </remarks>
internal sealed class IngredientService(
    IIngredientsDbContext db,
    IValidator<CreateIngredientCommand> createValidator,
    IValidator<UpdateIngredientCommand> updateValidator,
    ICurrentUser currentUser,
    ILogger<IngredientService> logger) : IIngredientService
{
    private const string CodeNumber = "CodeNumber";

    public async Task<PagedResult<IngredientListItemDto>> ListAsync(IngredientListQuery query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);

        var families = db.ChemicalFamilies;
        var functions = db.RegulatoryFunctions;
        var rows = db.Ingredients.AsNoTracking();

        rows = query.Status switch
        {
            IngredientStatusFilter.Inactive => rows.Where(i => !i.IsActive),
            IngredientStatusFilter.All => rows,
            _ => rows.Where(i => i.IsActive),
        };
        if (query.IncompleteOnly == true)
        {
            rows = rows.Where(i => i.IsIncomplete);
        }

        if (query.SearchTerm is { } term)
        {
            rows = rows.Where(i => i.Code.Contains(term)
                || i.InciName.Contains(term)
                || i.CasNumbers.Any(c => c.Number.Contains(term))
                || families.Any(f => f.Id == i.ChemicalFamilyId && f.Name.Contains(term))
                || functions.Any(f => f.Id == i.RegulatoryFunctionId && f.Name.Contains(term)));
        }

        var total = await rows.CountAsync(ct);

        var sort = query.Sort?.ToUpperInvariant();
        var ordered = sort switch
        {
            "NAME" => query.Desc ? rows.OrderByDescending(i => i.InciName) : rows.OrderBy(i => i.InciName),
            "FAMILY" => query.Desc
                ? rows.OrderByDescending(i => families.Where(f => f.Id == i.ChemicalFamilyId).Select(f => f.Name).FirstOrDefault())
                : rows.OrderBy(i => families.Where(f => f.Id == i.ChemicalFamilyId).Select(f => f.Name).FirstOrDefault()),
            "FUNCTION" => query.Desc
                ? rows.OrderByDescending(i => functions.Where(f => f.Id == i.RegulatoryFunctionId).Select(f => f.Name).FirstOrDefault())
                : rows.OrderBy(i => functions.Where(f => f.Id == i.RegulatoryFunctionId).Select(f => f.Name).FirstOrDefault()),

            // "Used in" is 0 for every ingredient until the Samples module exists, so it sorts by code.
            _ => query.Desc && sort != "USEDIN"
                ? rows.OrderByDescending(i => EF.Property<int>(i, CodeNumber))
                : rows.OrderBy(i => EF.Property<int>(i, CodeNumber)),
        };

        var page = await ordered
            .ThenBy(i => EF.Property<int>(i, CodeNumber))
            .Skip(query.Skip)
            .Take(query.SafePageSize)
            .Select(i => new IngredientListItemDto(
                i.Id,
                i.Code,
                i.InciName,
                families.Where(f => f.Id == i.ChemicalFamilyId).Select(f => f.Name).FirstOrDefault(),
                i.CasNumbers.OrderBy(c => c.Id).Select(c => c.Number).ToList(),
                functions.Where(f => f.Id == i.RegulatoryFunctionId).Select(f => f.Name).FirstOrDefault(),
                0,
                i.IsIncomplete,
                i.IsActive))
            .ToListAsync(ct);

        return new PagedResult<IngredientListItemDto>(page, total, query.SafePage, query.SafePageSize);
    }

    public async Task<Result<IngredientDetailsDto>> GetAsync(int id, CancellationToken ct)
    {
        var families = db.ChemicalFamilies;
        var functions = db.RegulatoryFunctions;
        var row = await db.Ingredients
            .AsNoTracking()
            .Where(i => i.Id == id)
            .Select(i => new
            {
                Ingredient = i,
                ChemicalFamily = families.Where(f => f.Id == i.ChemicalFamilyId).Select(f => f.Name).FirstOrDefault(),
                RegulatoryFunction = functions.Where(f => f.Id == i.RegulatoryFunctionId).Select(f => f.Name).FirstOrDefault(),
                CasNumbers = i.CasNumbers.OrderBy(c => c.Id).Select(c => c.Number).ToList(),
            })
            .SingleOrDefaultAsync(ct);

        return row is null
            ? Result<IngredientDetailsDto>.Failure(NotFound())
            : Result<IngredientDetailsDto>.Success(row.Ingredient.ToDetailsDto(row.ChemicalFamily, row.RegulatoryFunction, row.CasNumbers));
    }

    public async Task<IngredientLookupsDto> GetLookupsAsync(int? chemicalFamilyId, int? regulatoryFunctionId, CancellationToken ct) =>
        new(await LookupAsync(db.ChemicalFamilies, chemicalFamilyId, ct), await LookupAsync(db.RegulatoryFunctions, regulatoryFunctionId, ct));

    public async Task<Result<int>> CreateAsync(CreateIngredientCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var errors = await ValidateAsync(createValidator, command, current: null, ct);
        if (errors.Count > 0)
        {
            return Result<int>.Failure(errors);
        }

        var ingredient = new Ingredient(
            command.InciName, command.ChemicalFamilyId, command.RegulatoryFunctionId, command.ToFacts(), command.CasNumbers);
        db.Ingredients.Add(ingredient);

        if (await SaveAsync(command.InciName, ingredient.Id, ct) is { } error)
        {
            return Result<int>.Failure(error);
        }

        logger.LogInformation("Ingredient {IngredientId} created by {UserId}", ingredient.Id, currentUser.UserId);
        return Result<int>.Success(ingredient.Id);
    }

    public async Task<Result> UpdateAsync(UpdateIngredientCommand command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(command);

        var ingredient = await db.Ingredients.Include(i => i.CasNumbers).SingleOrDefaultAsync(i => i.Id == command.Id, ct);
        if (ingredient is null)
        {
            return Result.Failure(NotFound());
        }

        if (!ingredient.RowVersion.AsSpan().SequenceEqual(command.RowVersion))
        {
            return Result.Failure(Changed());
        }

        var errors = await ValidateAsync(updateValidator, command, ingredient, ct);
        if (errors.Count > 0)
        {
            return Result.Failure(errors);
        }

        db.ExpectRowVersion(ingredient, command.RowVersion);
        ingredient.Rename(command.InciName);
        ingredient.Classify(command.ChemicalFamilyId, command.RegulatoryFunctionId);
        ingredient.Record(command.ToFacts());
        if (ingredient.SetCasNumbers(command.CasNumbers))
        {
            db.MarkChanged(ingredient);
        }

        if (await SaveAsync(command.InciName, ingredient.Id, ct) is { } error)
        {
            return Result.Failure(error);
        }

        logger.LogInformation("Ingredient {IngredientId} updated by {UserId}", ingredient.Id, currentUser.UserId);
        return Result.Success();
    }

    public Task<Result> DeactivateAsync(int id, CancellationToken ct) =>
        SetActiveAsync(id, isActive: false, ct);

    public Task<Result> ReactivateAsync(int id, CancellationToken ct) =>
        SetActiveAsync(id, isActive: true, ct);

    private async Task<Result> SetActiveAsync(int id, bool isActive, CancellationToken ct)
    {
        var ingredient = await db.Ingredients.SingleOrDefaultAsync(i => i.Id == id, ct);
        if (ingredient is null)
        {
            return Result.Failure(NotFound());
        }

        // Rule 7 (no deactivating while a sample or order uses it) is checked here once those modules exist.
        if (isActive)
        {
            ingredient.Reactivate();
        }
        else
        {
            ingredient.Deactivate();
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(Changed());
        }

        logger.LogInformation(
            "Ingredient {IngredientId} {Change} by {UserId}", id, isActive ? "reactivated" : "deactivated", currentUser.UserId);
        return Result.Success();
    }

    /// <summary>Field rules, then the rules that need the database: unique name, list entries that exist and are active.</summary>
    private async Task<List<Error>> ValidateAsync<T>(IValidator<T> validator, T command, Ingredient? current, CancellationToken ct)
        where T : IngredientFields
    {
        var validation = await validator.ValidateAsync(command, ct);
        var errors = validation.Errors
            .Select(e => Error.Validation($"Ingredients.{e.ErrorCode}", e.ErrorMessage, FieldName(e.PropertyName)))
            .ToList();
        if (errors.Count > 0)
        {
            return errors;
        }

        if (await FindDuplicateAsync(command.InciName, current?.Id, ct) is { } duplicate)
        {
            errors.Add(duplicate);
        }

        if (command.ChemicalFamilyId is { } familyId
            && !await CanPickAsync(db.ChemicalFamilies, familyId, current?.ChemicalFamilyId, ct))
        {
            errors.Add(Error.Validation(
                "Ingredients.UnknownChemicalFamily",
                "Choose a chemical family from the list. Deactivated families can't be picked.",
                nameof(IngredientFields.ChemicalFamilyId)));
        }

        if (command.RegulatoryFunctionId is { } functionId
            && !await CanPickAsync(db.RegulatoryFunctions, functionId, current?.RegulatoryFunctionId, ct))
        {
            errors.Add(Error.Validation(
                "Ingredients.UnknownRegulatoryFunction",
                "Choose a regulatory function from the list. Deactivated functions can't be picked.",
                nameof(IngredientFields.RegulatoryFunctionId)));
        }

        return errors;
    }

    /// <summary>
    /// Saves. Someone else's save in between gives "changed"; a name taken in between (the unique index) gives the
    /// duplicate message. Returns null on success.
    /// </summary>
    private async Task<Error?> SaveAsync(string inciName, int ingredientId, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Changed();
        }
        catch (DbUpdateException)
        {
            if (await FindDuplicateAsync(inciName, ingredientId == 0 ? null : ingredientId, ct) is { } duplicate)
            {
                return duplicate;
            }

            throw;
        }
    }

    /// <summary>Rule 2: names are unique ignoring case and spacing; the message points to the existing ingredient.</summary>
    private async Task<Error?> FindDuplicateAsync(string inciName, int? exceptId, CancellationToken ct)
    {
        var key = Ingredient.KeyFor(inciName.Trim());
        var duplicate = await db.Ingredients
            .AsNoTracking()
            .Where(i => i.NameKey == key && i.Id != exceptId)
            .Select(i => new { i.InciName, i.Code })
            .FirstOrDefaultAsync(ct);

        return duplicate is null
            ? null
            : Error.Validation(
                "Ingredients.DuplicateName",
                $"{duplicate.InciName} already exists as {duplicate.Code}. Open that ingredient instead of adding it again.",
                nameof(IngredientFields.InciName));
    }

    /// <summary>An active entry, or the one the ingredient already has even if it was deactivated since.</summary>
    private static async Task<bool> CanPickAsync(IQueryable<ReferenceEntry> list, int id, int? currentId, CancellationToken ct) =>
        await list.AnyAsync(e => e.Id == id && (e.IsActive || e.Id == currentId), ct);

    private static async Task<IReadOnlyList<LookupItemDto>> LookupAsync(IQueryable<ReferenceEntry> list, int? keepId, CancellationToken ct)
    {
        var entries = await list
            .Where(e => e.IsActive || e.Id == keepId)
            .OrderBy(e => e.Name)
            .Select(e => new { e.Id, e.Name, e.IsActive })
            .ToListAsync(ct);
        return [.. entries.Select(e => new LookupItemDto(e.Id, e.IsActive ? e.Name : $"{e.Name} (inactive)"))];
    }

    /// <summary>"CasNumbers[2]" belongs to the CasNumbers field on the form.</summary>
    private static string FieldName(string propertyName)
    {
        var bracket = propertyName.IndexOf('[', StringComparison.Ordinal);
        return bracket < 0 ? propertyName : propertyName[..bracket];
    }

    private static Error NotFound() => Error.NotFound(
        "Ingredients.NotFound",
        "This ingredient doesn't exist. Go back to the Ingredient List and search for it.");

    private static Error Changed() => Error.Conflict(
        "Ingredients.Changed",
        "Someone else saved this ingredient after you opened it. Reload the page to see their changes, then make yours again.");
}
