using IndiaWorks.Application.Features.E13.Create;

namespace IndiaWorks.IntegrationTests;

internal sealed class TestAdminAuditStore : IAdminAuditStore
{
    public List<AdminAuditRecord> Records { get; } = [];
    public Task RecordAsync(AdminAuditRecord record, CancellationToken cancellationToken = default) { Records.Add(record); return Task.CompletedTask; }
}
