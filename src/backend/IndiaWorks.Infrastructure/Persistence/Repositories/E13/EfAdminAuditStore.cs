using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Infrastructure.Persistence.Models;
namespace IndiaWorks.Infrastructure.Persistence.Repositories.E13;
public sealed class EfAdminAuditStore(AppDbContext db) : IAdminAuditStore
{
    public async Task RecordAsync(AdminAuditRecord record, CancellationToken cancellationToken = default)
    {
        db.Set<AdminAuditEntry>().Add(AdminAuditEntry.From(record));
        await db.SaveChangesAsync(cancellationToken);
    }
}
