using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.Create;

internal sealed class InMemoryAdminAuditStore : IAdminAuditStore
{
    private readonly ConcurrentDictionary<Guid, AdminAuditRecord> _records = new();

    public IReadOnlyDictionary<Guid, AdminAuditRecord> Records => _records;

    public Task RecordAsync(AdminAuditRecord record, CancellationToken cancellationToken = default)
    {
        _records[record.Id] = record;
        return Task.CompletedTask;
    }
}
