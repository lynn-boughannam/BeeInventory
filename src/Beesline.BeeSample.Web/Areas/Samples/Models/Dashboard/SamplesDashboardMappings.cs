using System.Globalization;
using Beesline.BeeSample.Samples.Application.Dashboard;
using Beesline.BeeSample.Web.Areas.Samples.Models.Reports;
using Beesline.BeeSample.Web.Areas.Samples.Models.Requests;
using Beesline.BeeSample.Web.Infrastructure;
using Beesline.BeeSample.Web.TagHelpers;

namespace Beesline.BeeSample.Web.Areas.Samples.Models.Dashboard;

/// <summary>DTO → dashboard view model, written out by hand (AI_GUIDELINES §7).</summary>
public static class SamplesDashboardMappings
{
    public static SamplesDashboardViewModel ToViewModel(this SamplesDashboardDto dto, bool canManage)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var overdue = dto.CheckedOut.Count(p => p.IsOverdue);
        var late = dto.CheckedOut.Count(p => p.IsLate);
        return new SamplesDashboardViewModel
        {
            CanManage = canManage,
            Active = BeeFormat.Count(dto.Active),
            ActiveCaption = $"{BeeFormat.Count(dto.Available)} with stock left",
            ZeroStock = BeeFormat.Count(dto.ZeroStock),
            ZeroStockCaption = $"{Percent(dto.ZeroStock, dto.Active)} of active samples",
            Discarded = BeeFormat.Count(dto.Discarded),
            PendingRequests = BeeFormat.Count(dto.PendingRequests),
            PendingCaption = canManage ? "Waiting for you to give or reject" : "Your requests not yet answered",
            CheckedOut = BeeFormat.Count(dto.CheckedOut.Count),
            CheckedOutCaption = overdue > 0
                ? $"{BeeFormat.Count(overdue)} overdue (14 days or more)"
                : late > 0 ? $"{BeeFormat.Count(late)} out 10 days or more" : "None overdue",
            CheckedOutTone = overdue > 0 ? KpiTone.Danger : late > 0 ? KpiTone.Warning : KpiTone.Neutral,
            StockHealth = dto.Active == 0
                ? []
                :
                [
                    new BarItem("Available", $"{BeeFormat.Count(dto.Available)} ({Percent(dto.Available, dto.Active)})", dto.Available),
                    new BarItem("Zero stock", $"{BeeFormat.Count(dto.ZeroStock)} ({Percent(dto.ZeroStock, dto.Active)})", dto.ZeroStock),
                ],
            ByCategory = ExpiryReportMappings.Bars(dto.ByCategory),
            Holders = [.. dto.CheckedOut
                .GroupBy(p => p.HeldBy, StringComparer.OrdinalIgnoreCase)
                .Select(g => new HolderViewModel(
                    g.First().HeldBy,
                    g.Count() == 1 ? "1 piece" : $"{BeeFormat.Count(g.Count())} pieces",
                    [.. g.Select(p => new HeldPieceViewModel(
                        p.SampleId, p.SampleCode, p.RmName, $"#{p.PieceNumber.ToString(CultureInfo.InvariantCulture)}",
                        $"{BeeFormat.Weight(p.RemainingGrams)} g", RequestViewModelMappings.OutText(p),
                        p.IsOverdue ? BadgeTone.Danger : p.IsLate ? BadgeTone.Warning : null))]))],
            Activity = [.. dto.RecentActivity.Select(a => new ActivityRowViewModel(
                BeeFormat.Date(a.On), a.SampleId, a.SampleCode, a.RmName, a.Kind, a.Description, a.LoggedBy))],
        };
    }

    private static string Percent(int part, int whole) =>
        (whole == 0 ? 0 : (double)part / whole).ToString("0.0%", CultureInfo.InvariantCulture);
}
