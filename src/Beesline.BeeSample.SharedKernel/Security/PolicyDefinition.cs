namespace Beesline.BeeSample.SharedKernel.Security;

/// <summary>
/// An authorization policy a module needs, registered in DI by Add{Module}Module. The Web host turns every
/// definition into an ASP.NET Core policy, so modules don't depend on ASP.NET Core.
/// </summary>
/// <param name="Name">Policy name, a constant of the module ("Ingredients.Edit").</param>
/// <param name="Roles">The user needs one of these app roles. Empty means any signed-in user.</param>
public sealed record PolicyDefinition(string Name, IReadOnlyList<string> Roles);
