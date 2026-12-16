using Beesline.BeeSample.Ingredients.Domain;
using Beesline.BeeSample.SharedKernel.Auditing;

namespace Beesline.BeeSample.Ingredients.Application.Ingredients;

/// <summary>Entity ↔ DTO and command → domain value mappings.</summary>
internal static class IngredientMappings
{
    public static IngredientFacts ToFacts(this IngredientFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        return new IngredientFacts
        {
            MolecularFormula = fields.MolecularFormula,
            MolecularWeight = fields.MolecularWeight,
            EuRegulation = fields.EuRegulation,
            EuAnnex = fields.EuAnnex,
            Restriction = fields.Restriction,
            EuOpinion = fields.EuOpinion,
            ChinaListed = fields.ChinaListed,
            EndocrineDisruptor = fields.EndocrineDisruptor,
            Cmr = fields.Cmr,
            DermalAbsorption = fields.DermalAbsorption,
            Noael = fields.Noael,
            Biodegradability = fields.Biodegradability,
            Pbt = fields.Pbt,
            AquaticToxicity = fields.AquaticToxicity,
            HazardStatements = fields.HazardStatements,
            YukaRating = fields.YukaRating,
            InciBeautyRating = fields.InciBeautyRating,
            BeeslineRating = fields.BeeslineRating,
            Comments = fields.Comments,
        };
    }

    /// <summary>
    /// Audit names are the stored Entra object IDs until a user directory lookup exists.
    /// "Used in" stays empty until the Samples module exists.
    /// </summary>
    public static IngredientDetailsDto ToDetailsDto(
        this Ingredient ingredient, string? chemicalFamily, string? regulatoryFunction, IReadOnlyList<string> casNumbers)
    {
        ArgumentNullException.ThrowIfNull(ingredient);
        var f = ingredient.Facts;
        return new IngredientDetailsDto
        {
            Id = ingredient.Id,
            Code = ingredient.Code,
            InciName = ingredient.InciName,
            IsActive = ingredient.IsActive,
            IsIncomplete = ingredient.IsIncomplete,
            ChemicalFamilyId = ingredient.ChemicalFamilyId,
            ChemicalFamily = chemicalFamily,
            RegulatoryFunctionId = ingredient.RegulatoryFunctionId,
            RegulatoryFunction = regulatoryFunction,
            MolecularFormula = f.MolecularFormula,
            MolecularWeight = f.MolecularWeight,
            CasNumbers = casNumbers,
            EuRegulation = f.EuRegulation,
            EuAnnex = f.EuAnnex,
            Restriction = f.Restriction,
            EuOpinion = f.EuOpinion,
            ChinaListed = f.ChinaListed,
            EndocrineDisruptor = f.EndocrineDisruptor,
            Cmr = f.Cmr,
            DermalAbsorption = f.DermalAbsorption,
            Noael = f.Noael,
            Biodegradability = f.Biodegradability,
            Pbt = f.Pbt,
            AquaticToxicity = f.AquaticToxicity,
            HazardStatements = f.HazardStatements,
            YukaRating = f.YukaRating,
            InciBeautyRating = f.InciBeautyRating,
            BeeslineRating = f.BeeslineRating,
            Comments = f.Comments,
            UsedIn = [],
            Audit = new AuditInfo(ingredient.CreatedBy, ingredient.CreatedAtUtc, ingredient.ModifiedBy, ingredient.ModifiedAtUtc),
            RowVersion = ingredient.RowVersion,
        };
    }
}
