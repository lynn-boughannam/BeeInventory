using System.Security.Claims;
using Beesline.BeeSample.Samples;
using Beesline.BeeSample.Samples.Application.Dashboard;
using Beesline.BeeSample.Web.Areas.Samples.Models.Dashboard;
using Microsoft.AspNetCore.Authorization;

namespace Beesline.BeeSample.Web.Areas.Samples.Dashboard;

/// <summary>Loads the Samples dashboard once per page, however many of its widgets are drawn.</summary>
public sealed class SamplesDashboardData(IDashboardService dashboard, IAuthorizationService authorization)
{
    private Task<SamplesDashboardViewModel>? _model;

    public Task<SamplesDashboardViewModel> GetAsync(ClaimsPrincipal user, CancellationToken ct) => _model ??= LoadAsync(user, ct);

    private async Task<SamplesDashboardViewModel> LoadAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        var canManage = (await authorization.AuthorizeAsync(user, SamplesPolicies.Manage)).Succeeded;
        return (await dashboard.GetAsync(canManage, ct)).ToViewModel(canManage);
    }
}
