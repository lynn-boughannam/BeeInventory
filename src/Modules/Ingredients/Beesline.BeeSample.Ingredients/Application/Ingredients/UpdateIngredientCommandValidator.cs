namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>
/// The same field rules as Add. A missing or tampered row version is not a validation error: the service
/// reports it as "someone else saved this ingredient".
/// </summary>
internal sealed class UpdateIngredientCommandValidator : IngredientFieldsValidator<UpdateIngredientCommand>;
