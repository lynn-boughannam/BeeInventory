using Beesline.BeeSample.SharedKernel.Security;

namespace Beesline.BeeSample.Ingredients;

/// <summary>Authorization policies of the Ingredients module (ARCHITECTURE §7).</summary>
public static class IngredientsPolicies
{
    /// <summary>Open the Ingredient List and an ingredient's details. Every signed-in user (decision D10).</summary>
    public const string View = "Ingredients.View";

    /// <summary>Add, edit, deactivate and reactivate ingredients. Admin only, per the requirements.</summary>
    public const string Edit = "Ingredients.Edit";

    internal static IEnumerable<PolicyDefinition> All =>
    [
        new(View, []),
        new(Edit, [AppRoles.Admin, AppRoles.IngredientsEditor]),
    ];
}
