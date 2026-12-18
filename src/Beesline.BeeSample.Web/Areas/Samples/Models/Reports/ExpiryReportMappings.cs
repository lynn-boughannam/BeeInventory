using System.Globalization;
using Beesline.BeeSample.Samples.Application.Reports;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Reports;

/// <summary>Filters → query and DTO → page, written out by hand (AI_GUIDELINES §7).</summary>
public static class ExpiryReportMappings
{
    public static ExpiryReportQuery ToQuery(this ExpiryReportFilter filter, int defaultSplitYear)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return new ExpiryReportQuery(filter.ReceivedFrom, filter.ReceivedTo, filter.SplitYear ?? defaultSplitYear);
    }

    public static ExpiryReportPage ToPage(this ExpiryReportDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var year = dto.SplitYear.ToString(CultureInfo.InvariantCulture);
        return new ExpiryReportPage
        {
            InScope = Number(dto.InScope),
            Expired = Number(dto.Expired),
            ExpiredCaption = $"{Percent(dto.InScope == 0 ? 0 : (double)dto.Expired / dto.InScope)} of samples in scope",
            ExpiringSoon = Number(dto.ExpiringSoon),
            ExpiringSoonCaption = $"Before {BeeFormat.Date(dto.SoonBefore)}",
            Intake = $"{Number(dto.Older)} / {Number(dto.Recent)}",
            IntakeCaption = $"Received before {year} / from {year}",
            OlderTitle = $"Received before {year} ({Number(dto.Older)})",
            RecentTitle = $"Received from {year} ({Number(dto.Recent)})",
            ByLocation = Bars(dto.ExpiredByLocation),
            ByCategory = Bars(dto.ExpiredByCategory),
            ByHazard = Bars(dto.ExpiredByHazard),
            OlderMix = dto.Older == 0 ? [] : [.. dto.CategoryMix.Select(m => new BarItem(m.Label, Percent(m.OlderShare, whole: true), m.OlderShare))],
            RecentMix = dto.Recent == 0 ? [] : [.. dto.CategoryMix.Select(m => new BarItem(m.Label, Percent(m.RecentShare, whole: true), m.RecentShare))],
            Findings = [.. dto.Findings.Select(f => (f.Title, f.Text))],
        };
    }

    internal static List<BarItem> Bars(IEnumerable<ReportShareDto> shares) =>
        [.. shares.Select(s => new BarItem(s.Label, $"{Number(s.Count)} ({Percent(s.Share)})", s.Share))];

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>"10.9%", or "22%" for the category mix.</summary>
    private static string Percent(double share, bool whole = false) =>
        share.ToString(whole ? "0%" : "0.0%", CultureInfo.InvariantCulture);
}
