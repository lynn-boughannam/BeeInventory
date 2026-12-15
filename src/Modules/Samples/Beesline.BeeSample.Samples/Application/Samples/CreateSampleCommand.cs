using Beesline.BeeSample.Samples.Domain;

namespace Beesline.BeeSample.Samples.Application.Samples;

/// <summary>Add a raw-material sample. The code is assigned on save and never typed (decision D4, recommended).</summary>
public sealed record CreateSampleCommand : SampleFields;

/// <summary>The editable fields, shared by <see cref="CreateSampleCommand"/> and <see cref="UpdateSampleCommand"/>.</summary>
public abstract record SampleFields
{
    public required string RmName { get; init; }

    public required SampleCategory Category { get; init; }

    /// <summary>Required for Fragrance and dropped for any other category (sample rule 2).</summary>
    public FragranceOrientation? Orientation { get; init; }

    public required SampleSource Source { get; init; }

    public required int SupplierId { get; init; }

    public required int FunctionId { get; init; }

    public required int PhysicalFormId { get; init; }

    public required int ProjectId { get; init; }

    public required HazardClass HazardClass { get; init; }

    public required bool DocumentsAvailable { get; init; }

    /// <summary>Optional; its purpose is still to confirm (decision D14).</summary>
    public decimal? NetWeightGrams { get; init; }

    /// <summary>The INCI composition: at least one ingredient from the Ingredient List.</summary>
    public IReadOnlyList<int> IngredientIds { get; init; } = [];
}
