using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.Create;

/// <summary>
/// Persists admin audit records produced by <see cref="AdminAuthorizationPolicyAndAuditWrapper"/>.
/// The default in-memory implementation is used until a durable store is provided
/// by a later story; the interface is the public contract for audit consumers.
/// </summary>
public interface IAdminAuditStore
{
    /// <summary>
    /// Records a single admin audit entry. Sensitive values are never passed to
    /// this method; the caller must ensure the record content is sanitized.
    /// </summary>
    Task RecordAsync(AdminAuditRecord record, CancellationToken cancellationToken = default);
}
