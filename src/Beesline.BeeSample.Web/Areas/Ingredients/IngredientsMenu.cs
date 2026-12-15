using Beesline.BeeSample.Ingredients;
using Beesline.BeeSample.SharedKernel.Navigation;

namespace Beesline.BeeSample.Web.Areas.Ingredients;

/// <summary>Sidebar entry and record links of the Ingredients module (FEATURE_STANDARD §6).</summary>
public sealed class IngredientsMenu : INavigationContributor
{
    public const string Area = "Ingredients";

    /// <summary>Record type for &lt;record-link type="Ingredient"&gt;, usable from any module's page.</summary>
    public const string IngredientRecordType = "Ingredient";

    public IEnumerable<MenuItem> GetMenuItems() =>
    [
        new MenuItem("Ingredient List", "ingredient", "Ingredients") { Area = Area, Policy = IngredientsPolicies.View, Order = 20 },
    ];

    public IEnumerable<RecordLinkRoute> GetRecordLinks() =>
    [
        new RecordLinkRoute(IngredientRecordType, "Ingredients", "Details", Area),
    ];
}
