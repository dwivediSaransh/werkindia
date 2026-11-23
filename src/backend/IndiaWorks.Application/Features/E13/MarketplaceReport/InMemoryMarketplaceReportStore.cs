using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.MarketplaceReport;

public sealed class InMemoryMarketplaceReportStore : IMarketplaceReportStore
{
    private readonly ConcurrentDictionary<Guid, MarketplaceReportRecord> _reports = new();

    public Task SaveReportAsync(MarketplaceReportRecord record, CancellationToken cancellationToken = default)
    {
        _reports[record.Id] = record;
        return Task.CompletedTask;
    }

    public Task<MarketplaceReportRecord?> GetReportByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _reports.TryGetValue(id, out var record);
        return Task.FromResult(record);
    }

    public Task<IReadOnlyList<MarketplaceReportRecord>> GetReportsByTargetAsync(
        string targetType, string targetId, CancellationToken cancellationToken = default)
    {
        var matches = _reports.Values
            .Where(r => string.Equals(r.TargetType, targetType, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(r.TargetId, targetId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToList();

        return Task.FromResult<IReadOnlyList<MarketplaceReportRecord>>(matches);
    }
}
