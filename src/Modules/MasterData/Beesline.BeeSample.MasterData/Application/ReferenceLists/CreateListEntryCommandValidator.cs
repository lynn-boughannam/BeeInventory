using Beesline.BeeSample.MasterData.Domain;
using FluentValidation;

namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>Names are 1–100 characters (requirements, Ingredient lists and Shared lists).</summary>
internal sealed class CreateListEntryCommandValidator : AbstractValidator<CreateListEntryCommand>
{
    public CreateListEntryCommandValidator()
    {
        RuleFor(c => c.List).IsInEnum().WithMessage("Choose a list.");
        RuleFor(c => c.Name).IsListEntryName();
    }
}

/// <summary>The name rule shared by Add and Rename.</summary>
internal static class ListEntryNameRules
{
    public static IRuleBuilderOptions<T, string> IsListEntryName<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("Enter a name.")
            .Must(name => name is null || name.Trim().Length <= ListEntry.MaxNameLength)
            .WithMessage($"Shorten the name to {ListEntry.MaxNameLength} characters or fewer.");
}
