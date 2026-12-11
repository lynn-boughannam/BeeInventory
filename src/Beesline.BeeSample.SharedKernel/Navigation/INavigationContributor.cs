namespace Beesline.BeeSample.SharedKernel.Navigation;

/// <summary>
/// Implemented once per module ({Module}Menu.cs) and registered in DI by Add{Module}Module.
/// The layout builds the sidebar, breadcrumbs and record links from all registered contributors.
/// </summary>
public interface INavigationContributor
{
    IEnumerable<MenuItem> GetMenuItems();

    IEnumerable<RecordLinkRoute> GetRecordLinks();
}
