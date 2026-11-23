using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.MarketplaceReport;

public interface IMarketplaceReportStore
{
    Task SaveReportAsync(MarketplaceReportRecord record, CancellationToken cancellationToken = default);
    Task<MarketplaceReportRecord?> GetReportByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MarketplaceReportRecord>> GetReportsByTargetAsync(string targetType, string targetId, CancellationToken cancellationToken = default);
}
