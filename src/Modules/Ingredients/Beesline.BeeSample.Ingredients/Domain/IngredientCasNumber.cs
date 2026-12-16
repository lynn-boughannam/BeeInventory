namespace Beesline.BeeSample.Ingredients.Domain;

/// <summary>One CAS number of an ingredient (rule 3). Changed only through <see cref="Ingredient.SetCasNumbers"/>.</summary>
public sealed class IngredientCasNumber
{
    /// <summary>CAS numbers are at most 12 characters (1234567-89-0); some room for odd legacy values.</summary>
    public const int MaxLength = 20;

    internal IngredientCasNumber(string number)
    {
        if (number.Length > MaxLength)
        {
            throw new ArgumentException($"A CAS number is {MaxLength} characters at most.", nameof(number));
        }

        Number = number;
    }

    public int Id { get; private set; }

    public string Number { get; private set; }
}
