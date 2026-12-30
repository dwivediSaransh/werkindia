using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Infrastructure.Persistence.Models;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E13;

public sealed class EfAdminAuditStore(IServiceScopeFactory scopes) : IAdminAuditStore
{
    public async Task RecordAsync(AdminAuditRecord record, CancellationToken cancellationToken = default)
    {
        // Audit outcomes are independent of any pending changes in the request's DbContext.
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Set<AdminAuditEntry>().Add(AdminAuditEntry.From(record));
        await db.SaveChangesAsync(cancellationToken);
    }
}
