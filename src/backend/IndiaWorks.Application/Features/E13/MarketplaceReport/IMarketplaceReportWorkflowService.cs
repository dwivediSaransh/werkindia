using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.MarketplaceReport;

public interface IMarketplaceReportWorkflowService
{
    Task<MarketplaceReportResult> SubmitReportAsync(
        MarketplaceReportRequest request,
        CancellationToken cancellationToken = default);
}
