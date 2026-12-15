using Beesline.BeeSample.Ingredients.Domain;

namespace Beesline.BeeSample.Ingredients.Tests.Ingredients;

/// <summary>The ingredient rules the entity protects itself (requirements, Ingredient List rules 1–5).</summary>
public class IngredientTests
{
    [Fact]
    public void New_NameOnly_IsActiveAndIncomplete()
    {
        var ingredient = Create("  Lunaria Seed Ester ");

        ingredient.InciName.ShouldBe("Lunaria Seed Ester");
        ingredient.IsActive.ShouldBeTrue();
        ingredient.IsIncomplete.ShouldBeTrue();
        ingredient.Code.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void New_BlankName_Throws(string name)
    {
        Should.Throw<ArgumentException>(() => Create(name));
    }

    [Fact]
    public void New_NameLongerThanMax_Throws()
    {
        Should.Throw<ArgumentException>(() => Create(new string('a', Ingredient.MaxNameLength + 1)));
    }

    [Fact]
    public void Rename_DifferentCaseAndSpacing_GivesSameNameKey()
    {
        var first = Create("Cetearyl Amberol");
        var second = Create("cetearyl   AMBEROL");

        second.NameKey.ShouldBe(first.NameKey);
        first.NameKey.ShouldBe("CETEARYLAMBEROL");
    }

    [Fact]
    public void Record_OnlyNotAvailableOnCmr_ClearsIncompleteFlag()
    {
        var ingredient = Create("Opaline Silica");

        ingredient.Record(new IngredientFacts { Cmr = DossierAnswer.NotAvailable });

        ingredient.IsIncomplete.ShouldBeFalse();
    }

    [Fact]
    public void Record_OnlyIdentityFactsAndComments_StaysIncomplete()
    {
        var ingredient = Create("Opaline Silica");

        ingredient.Record(new IngredientFacts { MolecularFormula = "SiO2", MolecularWeight = 60.08m, Comments = "Invented" });

        ingredient.IsIncomplete.ShouldBeTrue();
    }

    [Fact]
    public void Record_BlankText_IsStoredAsNotRecorded()
    {
        var ingredient = Create("Opaline Silica");

        ingredient.Record(new IngredientFacts { EuAnnex = "   ", Restriction = " Invented limit " });

        ingredient.Facts.EuAnnex.ShouldBeNull();
        ingredient.Facts.Restriction.ShouldBe("Invented limit");
        ingredient.IsIncomplete.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Record_RatingOutsideOneToFive_Throws(int rating)
    {
        var ingredient = Create("Opaline Silica");

        Should.Throw<ArgumentOutOfRangeException>(() => ingredient.Record(new IngredientFacts { YukaRating = rating }));
    }

    [Fact]
    public void Record_UndefinedAnswer_Throws()
    {
        var ingredient = Create("Opaline Silica");

        Should.Throw<ArgumentOutOfRangeException>(() => ingredient.Record(new IngredientFacts { Pbt = (YesNoAnswer)9 }));
    }

    [Fact]
    public void SetCasNumbers_DuplicatesAndBlanks_AreIgnored()
    {
        var ingredient = Create("Opaline Silica", "9901-17-1", " 9901-17-1 ", "", "9902-24-2");

        ingredient.CasNumbers.Select(c => c.Number).ShouldBe(["9901-17-1", "9902-24-2"]);
    }

    [Fact]
    public void SetCasNumbers_SameNumbers_ReportsNoChange()
    {
        var ingredient = Create("Opaline Silica", "9901-17-1", "9902-24-2");
        var kept = ingredient.CasNumbers[0];

        var changed = ingredient.SetCasNumbers(["9902-24-2", "9901-17-1"]);

        changed.ShouldBeFalse();
        ingredient.CasNumbers[0].ShouldBeSameAs(kept);
    }

    [Fact]
    public void SetCasNumbers_OneRemovedOneAdded_KeepsTheRestAndReportsChange()
    {
        var ingredient = Create("Opaline Silica", "9901-17-1", "9902-24-2");

        var changed = ingredient.SetCasNumbers(["9902-24-2", "9903-31-3"]);

        changed.ShouldBeTrue();
        ingredient.CasNumbers.Select(c => c.Number).ShouldBe(["9902-24-2", "9903-31-3"]);
    }

    [Fact]
    public void DeactivateThenReactivate_TogglesIsActive()
    {
        var ingredient = Create("Opaline Silica");

        ingredient.Deactivate();
        ingredient.IsActive.ShouldBeFalse();

        ingredient.Reactivate();
        ingredient.IsActive.ShouldBeTrue();
    }

    private static Ingredient Create(string name, params string[] casNumbers) =>
        new(name, chemicalFamilyId: null, regulatoryFunctionId: null, new IngredientFacts(), casNumbers);
}
