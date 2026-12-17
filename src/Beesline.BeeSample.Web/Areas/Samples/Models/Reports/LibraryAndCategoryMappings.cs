using System.Globalization;
using Beesline.BeeSample.Samples.Application.Reports;
using Beesline.BeeSample.Samples.Domain;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Reports;

/// <summary>Filters → query and DTO → page, written out by hand (AI_GUIDELINES §7).</summary>
public static class LibraryAndCategoryMappings
{
    /// <summary>The design opens the deep-dive on Fragrance, the largest category.</summary>
    public const SampleCategory DefaultCategory = SampleCategory.Fragrance;

    public static LibraryStatusViewModel ToViewModel(this LibraryStatusDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new LibraryStatusViewModel
        {
            Active = Number(dto.Active),
            ActiveCaption = $"Not counting {Number(dto.Discarded)} discarded",
            Available = Number(dto.Available),
            AvailableCaption = $"{Percent(dto.Available, dto.Active)} have stock left",
            ZeroStock = Number(dto.ZeroStock),
            ZeroStockCaption = $"{Percent(dto.ZeroStock, dto.Active)} have nothing left",
            Used = Number(dto.Used),
            UsedCaption = $"{Percent(dto.Used, dto.Active)} have at least one return logged",
            ByCategory = Bars(dto.ByCategory),
            TopSuppliers = Bars(dto.TopSuppliers),
            TopLocationCategories = Bars(dto.TopLocationCategories),
            Findings = [.. dto.Findings.Select(f => (f.Title, f.Text))],
        };
    }

    /// <summary>Opens on the default category, so the form shows what is being reported on.</summary>
    public static void WithDefaults(this CategoryReportFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        filter.Category ??= DefaultCategory;
    }

    public static CategoryReportQuery ToQuery(this CategoryReportFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return new CategoryReportQuery(filter.Category ?? DefaultCategory, filter.ReceivedFrom, filter.ReceivedTo);
    }

    public static CategoryReportPage ToPage(this CategoryReportDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return new CategoryReportPage
        {
            Title = $"{dto.Category}: deep dive",
            InScope = Number(dto.InScope),
            InScopeLabel = $"{dto.Category} samples in scope",
            LibraryShare = Percent(dto.LibraryCount, dto.LibraryTotal),
            LibraryShareCaption = $"{Number(dto.LibraryCount)} of {Number(dto.LibraryTotal)} active samples",
            ReceiptsShare = Percent(dto.ReceiptsCount, dto.ReceiptsTotal),
            ReceiptsShareCaption = $"{Number(dto.ReceiptsCount)} of {Number(dto.ReceiptsTotal)} received in range",
            Used = Number(dto.Used),
            UsedCaption = $"{Percent(dto.Used, dto.InScope)} have at least one return logged",
            Held = [.. dto.Subcategories.Select(s => new BarItem(s.Label, Number(s.Count), s.Count))],
            UsedShare = [.. dto.Subcategories.Select(s => new BarItem(
                s.Label, s.UsedShare.ToString("0%", CultureInfo.InvariantCulture), s.UsedShare))],
            Findings = [.. dto.Findings.Select(f => (f.Title, f.Text))],
        };
    }

    private static List<BarItem> Bars(IEnumerable<ReportShareDto> shares) =>
        [.. shares.Select(s => new BarItem(s.Label, $"{Number(s.Count)} ({s.Share.ToString("0.0%", CultureInfo.InvariantCulture)})", s.Share))];

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Percent(int part, int whole) =>
        (whole == 0 ? 0 : (double)part / whole).ToString("0.0%", CultureInfo.InvariantCulture);
}
