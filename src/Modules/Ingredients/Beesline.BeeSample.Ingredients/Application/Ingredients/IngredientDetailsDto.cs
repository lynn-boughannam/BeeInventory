using Beesline.BeeSample.Ingredients.Domain;
using Beesline.BeeSample.SharedKernel.Auditing;

namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>The full ingredient, for the Details page and the Edit form.</summary>
public sealed record IngredientDetailsDto
{
    public required int Id { get; init; }

    public required string Code { get; init; }

    public required string InciName { get; init; }

    public required bool IsActive { get; init; }

    /// <summary>All 16 regulatory, safety, environmental and rating fields are empty (ingredient rule 5).</summary>
    public required bool IsIncomplete { get; init; }

    public int? ChemicalFamilyId { get; init; }

    public string? ChemicalFamily { get; init; }

    public int? RegulatoryFunctionId { get; init; }

    public string? RegulatoryFunction { get; init; }

    public string? MolecularFormula { get; init; }

    /// <summary>g/mol.</summary>
    public decimal? MolecularWeight { get; init; }

    public IReadOnlyList<string> CasNumbers { get; init; } = [];

    public YesNoAnswer? EuRegulation { get; init; }

    public string? EuAnnex { get; init; }

    public string? Restriction { get; init; }

    public string? EuOpinion { get; init; }

    public YesNoAnswer? ChinaListed { get; init; }

    public DossierAnswer? EndocrineDisruptor { get; init; }

    public DossierAnswer? Cmr { get; init; }

    public string? DermalAbsorption { get; init; }

    /// <summary>mg/kg bw/day.</summary>
    public decimal? Noael { get; init; }

    public Biodegradability? Biodegradability { get; init; }

    public YesNoAnswer? Pbt { get; init; }

    public YesNoAnswer? AquaticToxicity { get; init; }

    public string? HazardStatements { get; init; }

    /// <summary>1–5; 5 is best.</summary>
    public int? YukaRating { get; init; }

    public int? InciBeautyRating { get; init; }

    public int? BeeslineRating { get; init; }

    public string? Comments { get; init; }

    /// <summary>Samples that use the ingredient. Orders are added when the Orders module exists.</summary>
    public IReadOnlyList<IngredientUsageDto> UsedIn { get; init; } = [];

    public required AuditInfo Audit { get; init; }

    /// <summary>Concurrency token: an update must send back the value it read.</summary>
    public required byte[] RowVersion { get; init; }
}

/// <summary>A record that uses the ingredient.</summary>
public sealed record IngredientUsageDto(string SampleCode, string SampleName);
