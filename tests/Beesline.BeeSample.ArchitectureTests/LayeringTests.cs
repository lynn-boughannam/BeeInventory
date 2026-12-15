using System.Reflection;
using Beesline.BeeSample.Ingredients;
using Beesline.BeeSample.MasterData;
using Beesline.BeeSample.Samples;
using Beesline.BeeSample.SharedKernel.Domain;
using Beesline.BeeSample.Web.Controllers;
using NetArchTest.Rules;

namespace Beesline.BeeSample.ArchitectureTests;

/// <summary>
/// Layering and module-boundary rules on the compiled code (AI_GUIDELINES §4, ARCHITECTURE §2–§3).
/// While a module is still empty these rules have nothing to check and pass; they bite as soon as code arrives.
/// </summary>
public class LayeringTests
{
    private const string Root = "Beesline.BeeSample";

    private static readonly Dictionary<string, Assembly> _modules = new()
    {
        ["Ingredients"] = typeof(IngredientsModule).Assembly,
        ["MasterData"] = typeof(MasterDataModule).Assembly,
        ["Samples"] = typeof(SamplesModule).Assembly,
    };

    public static TheoryData<string> Modules => new(_modules.Keys);

    [Theory]
    [MemberData(nameof(Modules))]
    public void Domain_OfModule_HasNoInfrastructureOrWebDependencies(string module)
    {
        var result = Types.InAssembly(_modules[module])
            .That().ResideInNamespace($"{Root}.{module}.Domain")
            .ShouldNot().HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                "Microsoft.Extensions.Logging",
                "Microsoft.Extensions.Configuration",
                $"{Root}.{module}.Application",
                $"{Root}.{module}.Infrastructure")
            .GetResult();

        AssertSuccess(result, $"{module}.Domain");
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Application_OfModule_HasNoWebOrInfrastructureDependencies(string module)
    {
        var result = Types.InAssembly(_modules[module])
            .That().ResideInNamespace($"{Root}.{module}.Application")
            .ShouldNot().HaveDependencyOnAny(
                "Microsoft.AspNetCore",
                $"{Root}.{module}.Infrastructure")
            .GetResult();

        AssertSuccess(result, $"{module}.Application");
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Module_DoesNotUseAnotherModulesInternals(string module)
    {
        var otherInternals = _modules.Keys
            .Where(other => other != module)
            .SelectMany(other => new[]
            {
                $"{Root}.{other}.Domain",
                $"{Root}.{other}.Application",
                $"{Root}.{other}.Infrastructure",
            })
            .ToArray();

        var result = Types.InAssembly(_modules[module])
            .ShouldNot().HaveDependencyOnAny(otherInternals)
            .GetResult();

        AssertSuccess(result, module);
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Contracts_OfModule_HaveNoEfCoreOrWebDependencies(string module)
    {
        var contracts = Assembly.Load($"{Root}.{module}.Contracts");

        var result = Types.InAssembly(contracts)
            .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        AssertSuccess(result, $"{module}.Contracts");
    }

    [Fact]
    public void SharedKernel_HasNoWebOrModuleDependencies()
    {
        var modules = _modules.Keys.Select(m => $"{Root}.{m}").Append($"{Root}.Web").ToArray();

        var result = Types.InAssembly(typeof(Entity).Assembly)
            .ShouldNot().HaveDependencyOnAny([.. modules, "Microsoft.AspNetCore"])
            .GetResult();

        AssertSuccess(result, "SharedKernel");
    }

    [Fact]
    public void Controllers_DoNotUseEfCoreOrModuleInternals()
    {
        var forbidden = _modules.Keys
            .SelectMany(m => new[] { $"{Root}.{m}.Domain", $"{Root}.{m}.Infrastructure" })
            .Append("Microsoft.EntityFrameworkCore")
            .ToArray();

        var result = Types.InAssembly(typeof(HomeController).Assembly)
            .That().HaveNameEndingWith("Controller")
            .ShouldNot().HaveDependencyOnAny(forbidden)
            .GetResult();

        AssertSuccess(result, "Web controllers");
    }

    private static void AssertSuccess(NetArchTest.Rules.TestResult result, string scope)
    {
        var failing = result.FailingTypeNames ?? [];
        result.IsSuccessful.ShouldBeTrue($"{scope} breaks the architecture rules: {string.Join(", ", failing)}");
    }
}
