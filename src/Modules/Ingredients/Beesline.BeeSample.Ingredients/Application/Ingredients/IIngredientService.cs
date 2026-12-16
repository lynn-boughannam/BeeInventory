using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.SharedKernel.Results;

namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>
/// The only entry point the Ingredients controller uses (FEATURE_STANDARD §2). <see cref="IngredientService"/> uses
/// the database; <see cref="FakeIngredientService"/> serves invented data for demos and tests (Development only).
/// </summary>
public interface IIngredientService
{
    Task<PagedResult<IngredientListItemDto>> ListAsync(IngredientListQuery query, CancellationToken ct);

    /// <summary>Fails with NotFound when there is no ingredient with this ID.</summary>
    Task<Result<IngredientDetailsDto>> GetAsync(int id, CancellationToken ct);

    /// <summary>
    /// Active entries of the pick lists the form uses, plus the record's own entries if they were deactivated since,
    /// so saving the form doesn't silently clear them.
    /// </summary>
    Task<IngredientLookupsDto> GetLookupsAsync(int? chemicalFamilyId, int? regulatoryFunctionId, CancellationToken ct);

    /// <summary>Returns the new ingredient's ID. Fails on a duplicate INCI name.</summary>
    Task<Result<int>> CreateAsync(CreateIngredientCommand command, CancellationToken ct);

    /// <summary>Fails on a duplicate INCI name, or when someone else saved the ingredient first.</summary>
    Task<Result> UpdateAsync(UpdateIngredientCommand command, CancellationToken ct);

    /// <summary>Fails while any sample or order still uses the ingredient (ingredient rule 7).</summary>
    Task<Result> DeactivateAsync(int id, CancellationToken ct);

    Task<Result> ReactivateAsync(int id, CancellationToken ct);
}
