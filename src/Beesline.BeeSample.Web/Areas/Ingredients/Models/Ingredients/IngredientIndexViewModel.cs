using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.SharedKernel.Paging;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Ingredients.Models.Ingredients;

/// <summary>The Ingredient List: filters, sort and page from the URL, and one page of rows.</summary>
public sealed class IngredientIndexViewModel
{
    public required IngredientListQuery Query { get; init; }

    public required PagedResult<IngredientRowViewModel> Items { get; init; }

    /// <summary>Options of the "Data" filter; the empty option shows every ingredient.</summary>
    public static IReadOnlyList<SelectListItem> DataOptions => [new("Incomplete only", "true")];

    public static IngredientIndexViewModel From(IngredientListQuery query, PagedResult<IngredientListItemDto> result) =>
        new() { Query = query, Items = result.ToRows() };
}
