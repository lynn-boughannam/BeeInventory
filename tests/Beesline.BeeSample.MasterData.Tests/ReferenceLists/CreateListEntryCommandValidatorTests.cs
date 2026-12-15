using Beesline.BeeSample.MasterData.Application.ReferenceLists;
using Beesline.BeeSample.MasterData.Domain;

namespace Beesline.BeeSample.MasterData.Tests.ReferenceLists;

/// <summary>Names are 1–100 characters; the list must be a real one. Rename shares the name rule.</summary>
public class CreateListEntryCommandValidatorTests
{
    private readonly CreateListEntryCommandValidator _create = new();
    private readonly UpdateListEntryCommandValidator _update = new();

    [Fact]
    public void Validate_NameInAKnownList_IsValid()
    {
        _create.Validate(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, "Esters")).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankName_AsksForOne(string name)
    {
        var error = _create.Validate(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, name)).Errors.ShouldHaveSingleItem();

        error.ErrorMessage.ShouldBe("Enter a name.");
        error.PropertyName.ShouldBe(nameof(CreateListEntryCommand.Name));
    }

    [Fact]
    public void Validate_NameOfMaxLengthWithSpacesAround_IsValid()
    {
        var name = $"  {new string('a', ListEntry.MaxNameLength)}  ";

        _create.Validate(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, name)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_NameTooLong_AsksToShortenIt()
    {
        var error = _create.Validate(new CreateListEntryCommand(ReferenceList.ChemicalFamilies, new string('a', ListEntry.MaxNameLength + 1)))
            .Errors.ShouldHaveSingleItem();

        error.ErrorMessage.ShouldBe("Shorten the name to 100 characters or fewer.");
    }

    [Fact]
    public void Validate_UnknownList_IsInvalid()
    {
        var error = _create.Validate(new CreateListEntryCommand((ReferenceList)99, "Esters")).Errors.ShouldHaveSingleItem();

        error.PropertyName.ShouldBe(nameof(CreateListEntryCommand.List));
    }

    [Fact]
    public void ValidateRename_BlankName_AsksForOne()
    {
        var error = _update.Validate(new UpdateListEntryCommand(ReferenceList.RegulatoryFunctions, 1, " ", [1])).Errors.ShouldHaveSingleItem();

        error.ErrorMessage.ShouldBe("Enter a name.");
    }
}
