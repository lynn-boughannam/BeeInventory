using FluentValidation;

namespace Beesline.BeeSample.MasterData.Application.ReferenceLists;

/// <summary>
/// The same name rule as Add. A missing or tampered row version is not a validation error: the service reports
/// it as "someone else saved this entry".
/// </summary>
internal sealed class UpdateListEntryCommandValidator : AbstractValidator<UpdateListEntryCommand>
{
    public UpdateListEntryCommandValidator()
    {
        RuleFor(c => c.List).IsInEnum().WithMessage("Choose a list.");
        RuleFor(c => c.Name).IsListEntryName();
    }
}
