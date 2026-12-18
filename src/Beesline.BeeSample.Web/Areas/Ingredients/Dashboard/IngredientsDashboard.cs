using Beesline.BeeSample.Ingredients;
using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.Infrastructure.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace Beesline.BeeSample.Web.Areas.Ingredients.Dashboard;

/// <summary>The Ingredients module's part of the dashboard: incomplete ingredients, for whoever can fill them in.</summary>
public sealed class IngredientsDashboard : IDashboardContributor
{
    public IEnumerable<DashboardWidget> GetWidgets() =>
    [
        new DashboardWidget(IngredientsFiguresViewComponent.Name, DashboardSlot.Figures, 50) { Policy = IngredientsPolicies.Edit },
    ];
}

/// <summary>Incomplete ingredients (ingredient rule 5), opening the filtered Ingredient List.</summary>
public sealed class IngredientsFiguresViewComponent(IIngredientService ingredients) : ViewComponent
{
    public const string Name = "IngredientsFigures";

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var incomplete = await ingredients.ListAsync(new IngredientListQuery { IncompleteOnly = true, PageSize = 1 }, HttpContext.RequestAborted);
        return View("~/Areas/Ingredients/Views/Dashboard/_Figures.cshtml", BeeFormat.Count(incomplete.TotalCount));
    }
}
