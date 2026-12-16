using System.Globalization;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Beesline.BeeSample.Ingredients.Domain;
using FluentValidation;

namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

internal sealed class CreateIngredientCommandValidator : IngredientFieldsValidator<CreateIngredientCommand>;

/// <summary>
/// The field rules shared by Add and Edit. Only the INCI name is required (rule 1). Messages say what to do,
/// because the controller shows them next to the field.
/// </summary>
internal abstract class IngredientFieldsValidator<T> : AbstractValidator<T>
    where T : IngredientFields
{
    /// <summary>Digits, a hyphen, two digits, a hyphen, one check digit, for example 7732-18-5.</summary>
    private const string CasPattern = @"^\d{2,7}-\d{2}-\d$";

    private const int MaxCasNumbers = 20;

    protected IngredientFieldsValidator()
    {
        RuleFor(c => c.InciName)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Enter the INCI name.")
            .Must(name => name is null || name.Trim().Length <= Ingredient.MaxNameLength)
            .WithMessage($"Shorten the INCI name to {Ingredient.MaxNameLength} characters or fewer.");

        RuleFor(c => c.ChemicalFamilyId).GreaterThan(0).WithMessage("Choose a chemical family from the list.");
        RuleFor(c => c.RegulatoryFunctionId).GreaterThan(0).WithMessage("Choose a regulatory function from the list.");

        MaxLength(c => c.MolecularFormula, IngredientFacts.MaxFormulaLength, "molecular formula");
        RuleFor(c => c.MolecularWeight)
            .GreaterThan(0).LessThanOrEqualTo(IngredientFacts.MaxMeasure)
            .PrecisionScale(12, 4, ignoreTrailingZeros: true)
            .WithMessage("Enter a molecular weight above 0, with at most 4 decimals.");

        RuleFor(c => c.CasNumbers)
            .Must(list => list.Count <= MaxCasNumbers)
            .WithMessage($"Enter {MaxCasNumbers} CAS numbers or fewer.");
        RuleForEach(c => c.CasNumbers)
            .Must(number => string.IsNullOrWhiteSpace(number) || Regex.IsMatch(number.Trim(), CasPattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
            .WithMessage((_, number) => $"{number?.Trim()} isn't a CAS number. Enter it as digits and hyphens, for example 7732-18-5.");

        RuleFor(c => c.EuRegulation).IsInEnum().WithMessage("Choose an answer from the list.");
        MaxLength(c => c.EuAnnex, IngredientFacts.MaxAnnexLength, "EU annex");
        MaxLength(c => c.Restriction, IngredientFacts.MaxRestrictionLength, "restriction");
        MaxLength(c => c.EuOpinion, IngredientFacts.MaxOpinionLength, "EU opinion");
        RuleFor(c => c.ChinaListed).IsInEnum().WithMessage("Choose an answer from the list.");

        RuleFor(c => c.EndocrineDisruptor).IsInEnum().WithMessage("Choose an answer from the list.");
        RuleFor(c => c.Cmr).IsInEnum().WithMessage("Choose an answer from the list.");
        MaxLength(c => c.DermalAbsorption, IngredientFacts.MaxDermalAbsorptionLength, "dermal absorption");
        RuleFor(c => c.Noael)
            .GreaterThanOrEqualTo(0).LessThanOrEqualTo(IngredientFacts.MaxMeasure)
            .PrecisionScale(12, 4, ignoreTrailingZeros: true)
            .WithMessage("Enter a NOAEL of 0 or more, with at most 4 decimals.");

        RuleFor(c => c.Biodegradability).IsInEnum().WithMessage("Choose an answer from the list.");
        RuleFor(c => c.Pbt).IsInEnum().WithMessage("Choose an answer from the list.");
        RuleFor(c => c.AquaticToxicity).IsInEnum().WithMessage("Choose an answer from the list.");
        MaxLength(c => c.HazardStatements, IngredientFacts.MaxHazardStatementsLength, "hazard statements");

        Rating(c => c.YukaRating);
        Rating(c => c.InciBeautyRating);
        Rating(c => c.BeeslineRating);
        MaxLength(c => c.Comments, IngredientFacts.MaxCommentsLength, "comments");
    }

    private void MaxLength(Expression<Func<T, string?>> field, int max, string label) =>
        RuleFor(field)
            .Must(value => value is null || value.Trim().Length <= max)
            .WithMessage(string.Create(CultureInfo.InvariantCulture, $"Shorten the {label} to {max:N0} characters or fewer."));

    private void Rating(Expression<Func<T, int?>> field) =>
        RuleFor(field).InclusiveBetween(1, 5).WithMessage("Choose a rating from 1 to 5.");
}
