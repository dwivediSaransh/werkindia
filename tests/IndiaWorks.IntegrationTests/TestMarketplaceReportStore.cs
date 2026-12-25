using IndiaWorks.Application.Features.E13.MarketplaceReport;

namespace IndiaWorks.IntegrationTests;

internal sealed class TestMarketplaceReportStore : IMarketplaceReportStore
{
    private readonly Dictionary<Guid, MarketplaceReportRecord> records = new();
    public Task SaveReportAsync(MarketplaceReportRecord record, CancellationToken cancellationToken = default)
    {
        records[record.Id] = record;
        return Task.CompletedTask;
    }
    public Task<MarketplaceReportRecord?> GetReportByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(records.GetValueOrDefault(id));
    public Task<IReadOnlyList<MarketplaceReportRecord>> GetReportsByTargetAsync(string targetType, string targetId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<MarketplaceReportRecord>>(records.Values.Where(r => r.TargetType == targetType && r.TargetId == targetId).ToArray());
}
