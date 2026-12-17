using Beesline.BeeSample.SharedKernel.Results;

namespace Beesline.BeeSample.Samples.Application.Reports;

/// <summary>
/// The only entry point the Reports controller uses (FEATURE_STANDARD §2). Read-only; Admin only. Stage A is
/// served by <see cref="FakeReportService"/>; Stage B uses dedicated read-only queries (ARCHITECTURE §5).
/// </summary>
public interface IReportService
{
    Task<LibraryStatusDto> GetLibraryStatusAsync(CancellationToken ct);

    /// <summary>Fails on a reception date range that ends before it starts.</summary>
    Task<Result<ExpiryReportDto>> GetExpiryAsync(ExpiryReportQuery query, CancellationToken ct);

    /// <summary>Fails on a reception date range that ends before it starts.</summary>
    Task<Result<CategoryReportDto>> GetCategoryAsync(CategoryReportQuery query, CancellationToken ct);
}
