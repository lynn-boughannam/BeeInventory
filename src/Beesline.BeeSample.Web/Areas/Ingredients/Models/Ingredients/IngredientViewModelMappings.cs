using System.Globalization;
using Beesline.BeeSample.Ingredients.Application.Ingredients;
using Beesline.BeeSample.SharedKernel.Paging;
using Beesline.BeeSample.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Beesline.BeeSample.Web.Areas.Ingredients.Models.Ingredients;

/// <summary>DTO → view model and view model → command, written out by hand (AI_GUIDELINES §7).</summary>
public static class IngredientViewModelMappings
{
    private static readonly char[] _casSeparators = ['\r', '\n', ',', ' ', '\t', ';'];

    public static PagedResult<IngredientRowViewModel> ToRows(this PagedResult<IngredientListItemDto> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new PagedResult<IngredientRowViewModel>(
            [.. result.Items.Select(ToRow)], result.TotalCount, result.Page, result.PageSize);
    }

    public static IngredientRowViewModel ToRow(this IngredientListItemDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new IngredientRowViewModel(
            dto.Id,
            dto.Code,
            dto.InciName,
            dto.ChemicalFamily ?? BeeFormat.Missing,
            dto.CasNumbers.Count == 0 ? BeeFormat.Missing : string.Join(", ", dto.CasNumbers),
            dto.RegulatoryFunction ?? BeeFormat.Missing,
            dto.UsedInCount,
            dto.IsIncomplete,
            dto.IsActive);
    }

    public static IngredientDetailsViewModel ToDetailsViewModel(this IngredientDetailsDto dto, bool canEdit)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new IngredientDetailsViewModel
        {
            Id = dto.Id,
            Code = dto.Code,
            InciName = dto.InciName,
            IsActive = dto.IsActive,
            IsIncomplete = dto.IsIncomplete,
            ChemicalFamily = dto.ChemicalFamily,
            RegulatoryFunction = dto.RegulatoryFunction,
            MolecularFormula = dto.MolecularFormula,
            MolecularWeight = dto.MolecularWeight is null ? null : BeeFormat.Number(dto.MolecularWeight, 2),
            CasNumbers = dto.CasNumbers,
            YukaRating = dto.YukaRating,
            InciBeautyRating = dto.InciBeautyRating,
            BeeslineRating = dto.BeeslineRating,
            Comments = dto.Comments,
            EuRegulation = BeeFormat.Display(dto.EuRegulation),
            EuAnnex = dto.EuAnnex,
            Restriction = dto.Restriction,
            EuOpinion = dto.EuOpinion,
            ChinaListed = BeeFormat.Display(dto.ChinaListed),
            EndocrineDisruptor = BeeFormat.Display(dto.EndocrineDisruptor),
            Cmr = BeeFormat.Display(dto.Cmr),
            DermalAbsorption = dto.DermalAbsorption,
            Noael = dto.Noael is null ? null : BeeFormat.Number(dto.Noael, 2),
            Biodegradability = BeeFormat.Display(dto.Biodegradability),
            Pbt = BeeFormat.Display(dto.Pbt),
            AquaticToxicity = BeeFormat.Display(dto.AquaticToxicity),
            HazardStatements = dto.HazardStatements,
            UsedIn = [.. dto.UsedIn.Select(u => $"{u.SampleCode} · {u.SampleName}")],
            Audit = dto.Audit,
            CanEdit = canEdit,
        };
    }

    public static IngredientFormViewModel ToFormViewModel(this IngredientDetailsDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new IngredientFormViewModel
        {
            Id = dto.Id,
            RowVersion = Convert.ToBase64String(dto.RowVersion),
            InciName = dto.InciName,
            ChemicalFamilyId = dto.ChemicalFamilyId,
            RegulatoryFunctionId = dto.RegulatoryFunctionId,
            MolecularFormula = dto.MolecularFormula,
            MolecularWeight = dto.MolecularWeight,
            CasNumbers = string.Join(Environment.NewLine, dto.CasNumbers),
            EuRegulation = dto.EuRegulation,
            EuAnnex = dto.EuAnnex,
            Restriction = dto.Restriction,
            EuOpinion = dto.EuOpinion,
            ChinaListed = dto.ChinaListed,
            EndocrineDisruptor = dto.EndocrineDisruptor,
            Cmr = dto.Cmr,
            DermalAbsorption = dto.DermalAbsorption,
            Noael = dto.Noael,
            Biodegradability = dto.Biodegradability,
            Pbt = dto.Pbt,
            AquaticToxicity = dto.AquaticToxicity,
            HazardStatements = dto.HazardStatements,
            YukaRating = dto.YukaRating,
            InciBeautyRating = dto.InciBeautyRating,
            BeeslineRating = dto.BeeslineRating,
            Comments = dto.Comments,
        };
    }

    /// <summary>Fills the pick lists, which are not posted back with the form.</summary>
    public static IngredientFormViewModel WithLookups(this IngredientFormViewModel model, IngredientLookupsDto lookups)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(lookups);
        model.ChemicalFamilies = ToOptions(lookups.ChemicalFamilies);
        model.RegulatoryFunctions = ToOptions(lookups.RegulatoryFunctions);
        return model;
    }

    public static CreateIngredientCommand ToCreateCommand(this IngredientFormViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new CreateIngredientCommand
        {
            InciName = model.InciName ?? string.Empty,
            ChemicalFamilyId = model.ChemicalFamilyId,
            RegulatoryFunctionId = model.RegulatoryFunctionId,
            MolecularFormula = model.MolecularFormula,
            MolecularWeight = model.MolecularWeight,
            CasNumbers = SplitCasNumbers(model.CasNumbers),
            EuRegulation = model.EuRegulation,
            EuAnnex = model.EuAnnex,
            Restriction = model.Restriction,
            EuOpinion = model.EuOpinion,
            ChinaListed = model.ChinaListed,
            EndocrineDisruptor = model.EndocrineDisruptor,
            Cmr = model.Cmr,
            DermalAbsorption = model.DermalAbsorption,
            Noael = model.Noael,
            Biodegradability = model.Biodegradability,
            Pbt = model.Pbt,
            AquaticToxicity = model.AquaticToxicity,
            HazardStatements = model.HazardStatements,
            YukaRating = model.YukaRating,
            InciBeautyRating = model.InciBeautyRating,
            BeeslineRating = model.BeeslineRating,
            Comments = model.Comments,
        };
    }

    public static UpdateIngredientCommand ToUpdateCommand(this IngredientFormViewModel model, int id)
    {
        ArgumentNullException.ThrowIfNull(model);
        var fields = model.ToCreateCommand();
        return new UpdateIngredientCommand
        {
            Id = id,
            RowVersion = DecodeRowVersion(model.RowVersion),
            InciName = fields.InciName,
            ChemicalFamilyId = fields.ChemicalFamilyId,
            RegulatoryFunctionId = fields.RegulatoryFunctionId,
            MolecularFormula = fields.MolecularFormula,
            MolecularWeight = fields.MolecularWeight,
            CasNumbers = fields.CasNumbers,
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

    private static List<SelectListItem> ToOptions(IEnumerable<LookupItemDto> items) =>
        [.. items.Select(i => new SelectListItem(i.Name, i.Id.ToString(CultureInfo.InvariantCulture)))];

    private static List<string> SplitCasNumbers(string? text) =>
        string.IsNullOrWhiteSpace(text) ? [] : [.. text.Split(_casSeparators, StringSplitOptions.RemoveEmptyEntries)];

    /// <summary>A tampered or missing token gives an empty one, which the service treats as "changed by someone else".</summary>
    private static byte[] DecodeRowVersion(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return [];
        }

        var buffer = new byte[value.Length];
        return Convert.TryFromBase64String(value, buffer, out var written) ? buffer[..written] : [];
    }
}
