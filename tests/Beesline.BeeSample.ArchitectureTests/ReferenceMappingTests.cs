using Beesline.BeeSample.Ingredients;
using Beesline.BeeSample.MasterData;
using Beesline.BeeSample.Samples;
using Beesline.BeeSample.SharedKernel.Persistence;
using NetArchTest.Rules;

namespace Beesline.BeeSample.ArchitectureTests;

/// <summary>
/// ARCHITECTURE §5: a module maps another module's master data with a read-only *Ref class. Every such class
/// must be marked <see cref="IReadOnlyReference"/>, so the interceptor refuses to save it.
/// </summary>
public sealed class ReferenceMappingTests
{
    public static TheoryData<string> Modules => new(["Ingredients", "MasterData", "Samples"]);

    [Theory]
    [MemberData(nameof(Modules))]
    public void RefClasses_OfModule_AreMarkedReadOnly(string module)
    {
        var assembly = module switch
        {
            "Ingredients" => typeof(IngredientsModule).Assembly,
            "Samples" => typeof(SamplesModule).Assembly,
            _ => typeof(MasterDataModule).Assembly,
        };

        var result = Types.InAssembly(assembly)
            .That().HaveNameEndingWith("Ref")
            .Should().ImplementInterface(typeof(IReadOnlyReference))
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(
            $"{module} has *Ref classes that are not IReadOnlyReference: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
