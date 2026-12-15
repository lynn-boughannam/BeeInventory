using Beesline.BeeSample.MasterData.Domain;

namespace Beesline.BeeSample.MasterData.Tests.Domain;

/// <summary>Reference list rules: names 1–100 characters, unique ignoring case and spacing, deactivated not deleted.</summary>
public class ListEntryTests
{
    [Fact]
    public void Constructor_NameWithSpaces_TrimsNameAndBuildsKey()
    {
        var family = new ChemicalFamily("  Fatty  alcohols ");

        family.Name.ShouldBe("Fatty  alcohols");
        family.NameKey.ShouldBe("FATTYALCOHOLS");
        family.IsActive.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyName_Throws(string name)
    {
        Should.Throw<ArgumentException>(() => new RegulatoryFunction(name));
    }

    [Fact]
    public void Rename_NameOver100Characters_ThrowsAndKeepsOldName()
    {
        var family = new ChemicalFamily("Esters");

        Should.Throw<ArgumentException>(() => family.Rename(new string('x', 101)));

        family.Name.ShouldBe("Esters");
    }

    [Fact]
    public void Rename_NewName_UpdatesKey()
    {
        var function = new RegulatoryFunction("Emollient");

        function.Rename("Skin conditioning");

        function.NameKey.ShouldBe("SKINCONDITIONING");
    }

    [Fact]
    public void KeyFor_DifferentCaseAndSpacing_GivesSameKey()
    {
        ListEntry.KeyFor("Fatty Alcohols").ShouldBe(ListEntry.KeyFor("fatty\talcohols "));
    }

    [Fact]
    public void Deactivate_ThenReactivate_TogglesIsActive()
    {
        var family = new ChemicalFamily("Esters");

        family.Deactivate();
        family.IsActive.ShouldBeFalse();

        family.Reactivate();
        family.IsActive.ShouldBeTrue();
    }
}
