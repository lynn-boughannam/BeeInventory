using System.ComponentModel.DataAnnotations;
using Beesline.BeeSample.SharedKernel.Paging;

namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>
/// Ingredient List filters, on top of paging, sorting and search. Search matches the INCI name, code,
/// CAS numbers, chemical family and regulatory function.
/// </summary>
public sealed class IngredientListQuery : ListQuery
{
    public const string SortByCode = "code";
    public const string SortByName = "name";
    public const string SortByFamily = "family";
    public const string SortByFunction = "function";
    public const string SortByUsedIn = "usedin";

    /// <summary>Null shows active ingredients only.</summary>
    [Display(Name = "Show")]
    public IngredientStatusFilter? Status { get; init; }

    /// <summary>Only ingredients with no regulatory, safety, environmental or rating data.</summary>
    [Display(Name = "Data")]
    public bool? IncompleteOnly { get; init; }
}

/// <summary>Which ingredients the list shows besides the active ones.</summary>
public enum IngredientStatusFilter
{
    [Display(Name = "Inactive")]
    Inactive = 1,
    [Display(Name = "Active and inactive")]
    All = 2,
}
