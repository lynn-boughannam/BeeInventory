using System.Xml.Linq;

namespace Beesline.BeeSample.ArchitectureTests;

/// <summary>
/// Project reference rules (ARCHITECTURE §2), checked on the .csproj files so that a reference
/// fails the build even before any code uses it.
/// </summary>
public class ProjectReferenceTests
{
    private const string Prefix = "Beesline.BeeSample.";
    private const string SharedKernel = Prefix + "SharedKernel";
    private const string Web = Prefix + "Web";

    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<string>>> _references = new(LoadSourceProjects);

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> SourceProjects => _references.Value;

    [Fact]
    public void SharedKernel_ReferencesNoSolutionProject()
    {
        SourceProjects[SharedKernel].ShouldBeEmpty();
    }

    [Fact]
    public void ContractsProjects_ReferenceOnlySharedKernel()
    {
        var contracts = SourceProjects.Where(p => IsContracts(p.Key)).ToList();
        contracts.ShouldNotBeEmpty();

        foreach (var (project, references) in contracts)
        {
            references.Where(r => r != SharedKernel)
                .ShouldBeEmpty($"{project} may reference SharedKernel only.");
        }
    }

    [Fact]
    public void ModuleProjects_ReferenceOnlySharedKernelAndContracts()
    {
        var modules = SourceProjects.Where(p => IsModuleInternal(p.Key)).ToList();
        modules.ShouldNotBeEmpty();

        foreach (var (project, references) in modules)
        {
            references.Where(r => r != SharedKernel && !IsContracts(r))
                .ShouldBeEmpty($"{project} may reference SharedKernel and .Contracts projects only, never another module's internals or the Web host.");
        }
    }

    [Fact]
    public void ModuleInternalProjects_AreReferencedOnlyByWeb()
    {
        foreach (var (project, references) in SourceProjects.Where(p => p.Key != Web))
        {
            references.Where(IsModuleInternal)
                .ShouldBeEmpty($"{project} references a module's internal project; use its .Contracts instead.");
        }
    }

    private static bool IsContracts(string project) => project.EndsWith(".Contracts", StringComparison.Ordinal);

    private static bool IsModuleInternal(string project) =>
        project.StartsWith(Prefix, StringComparison.Ordinal)
        && !IsContracts(project)
        && project != SharedKernel
        && project != Web;

    private static Dictionary<string, IReadOnlyList<string>> LoadSourceProjects()
    {
        var src = Path.Combine(RepositoryRoot.Path, "src");
        return Directory.EnumerateFiles(src, "*.csproj", SearchOption.AllDirectories)
            .ToDictionary(
                ProjectName,
                file => (IReadOnlyList<string>)XDocument.Load(file)
                    .Descendants("ProjectReference")
                    .Select(r => ProjectName((string)r.Attribute("Include")!))
                    .ToList());
    }

    private static string ProjectName(string path)
    {
        // ProjectReference paths use backslashes; normalise so this also works on Linux CI agents.
        return Path.GetFileNameWithoutExtension(path.Replace('\\', Path.DirectorySeparatorChar));
    }
}
