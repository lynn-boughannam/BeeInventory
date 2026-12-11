namespace Beesline.BeeSample.SharedKernel.Navigation;

/// <summary>Where a sidebar entry sits: the main list, or the admin block under the divider.</summary>
public enum MenuSection
{
    Main,
    Admin,
}

/// <summary>
/// One sidebar entry, registered by a module's {Module}Menu.cs (FEATURE_STANDARD §6).
/// Entries with a <see cref="Policy"/> are only shown to users who pass it.
/// </summary>
/// <param name="Title">Text shown in the sidebar and the breadcrumb.</param>
/// <param name="Icon">Name of an icon in the Web project's icon set.</param>
/// <param name="Controller">MVC controller the entry opens.</param>
public sealed record MenuItem(string Title, string Icon, string Controller)
{
    public string Action { get; init; } = "Index";

    public string? Area { get; init; }

    public string? Policy { get; init; }

    public int Order { get; init; }

    /// <summary>Entries with the same group are shown together under a collapsible heading.</summary>
    public string? Group { get; init; }

    public string? GroupIcon { get; init; }

    public MenuSection Section { get; init; } = MenuSection.Main;
}
