namespace Beesline.BeeSample.SharedKernel.Security;

/// <summary>
/// App roles defined in the Entra ID app registration and assigned to security groups (ARCHITECTURE §7).
/// Modules build their policies from these; code never checks a role name typed as text.
/// </summary>
public static class AppRoles
{
    public const string User = "BeeSample.User";
    public const string Admin = "BeeSample.Admin";
    public const string Formulator = "Formulator";
    public const string SamplesKeeper = "Samples.Keeper";
    public const string IngredientsEditor = "Ingredients.Editor";
}
