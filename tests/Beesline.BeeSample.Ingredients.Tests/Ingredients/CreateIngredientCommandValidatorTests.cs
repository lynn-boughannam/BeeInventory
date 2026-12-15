using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.Ingredients.Domain;

namespace Beesline.BeeSample.Ingredients.Tests.Ingredients;

/// <summary>Field rules for Add (and Edit, which shares them). Only the INCI name is required (rule 1).</summary>
public class CreateIngredientCommandValidatorTests
{
    private readonly CreateIngredientCommandValidator _validator = new();

    [Fact]
    public void Validate_NameOnly_IsValid()
    {
        _validator.Validate(new CreateIngredientCommand { InciName = "Lunaria Seed Ester" }).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Validate_EveryFieldFilledCorrectly_IsValid()
    {
        var command = new CreateIngredientCommand
        {
            InciName = "Lunaria Seed Ester",
            ChemicalFamilyId = 1,
            RegulatoryFunctionId = 2,
            MolecularFormula = "C10H20O2",
            MolecularWeight = 172.2646m,
            CasNumbers = ["7732-18-5", " 64-17-5 "],
            EuRegulation = YesNoAnswer.Yes,
            EndocrineDisruptor = DossierAnswer.NotAvailable,
            Noael = 0,
            Biodegradability = Biodegradability.ReadilyBiodegradable,
            YukaRating = 5,
        };

        var result = _validator.Validate(command);

        result.IsValid.ShouldBeTrue(string.Join("; ", result.Errors));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_BlankName_AsksForIt(string name)
    {
        var result = _validator.Validate(new CreateIngredientCommand { InciName = name });

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Enter the INCI name.");
    }

    [Fact]
    public void Validate_NameTooLong_AsksToShortenIt()
    {
        var result = _validator.Validate(new CreateIngredientCommand { InciName = new string('a', Ingredient.MaxNameLength + 1) });

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(CreateIngredientCommand.InciName));
    }

    [Theory]
    [InlineData("7732185")]
    [InlineData("77-32-18-5")]
    [InlineData("ABC-12-3")]
    public void Validate_BadCasNumber_NamesTheNumber(string cas)
    {
        var result = _validator.Validate(new CreateIngredientCommand { InciName = "X", CasNumbers = ["7732-18-5", cas] });

        var error = result.Errors.ShouldHaveSingleItem();
        error.PropertyName.ShouldStartWith(nameof(CreateIngredientCommand.CasNumbers));
        error.ErrorMessage.ShouldContain(cas);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Validate_RatingOutsideOneToFive_IsInvalid(int rating)
    {
        var result = _validator.Validate(new CreateIngredientCommand { InciName = "X", BeeslineRating = rating });

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Choose a rating from 1 to 5.");
    }

    [Fact]
    public void Validate_ZeroMolecularWeight_IsInvalid()
    {
        var result = _validator.Validate(new CreateIngredientCommand { InciName = "X", MolecularWeight = 0 });

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(CreateIngredientCommand.MolecularWeight));
    }

    [Fact]
    public void Validate_UndefinedAnswer_IsInvalid()
    {
        var result = _validator.Validate(new CreateIngredientCommand { InciName = "X", Cmr = (DossierAnswer)9 });

        result.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(CreateIngredientCommand.Cmr));
    }

    [Fact]
    public void Validate_CommentsTooLong_AsksToShortenThem()
    {
        var result = _validator.Validate(new CreateIngredientCommand
        {
            InciName = "X",
            Comments = new string('a', IngredientFacts.MaxCommentsLength + 1),
        });

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("Shorten the comments to 2,000 characters or fewer.");
    }
}
