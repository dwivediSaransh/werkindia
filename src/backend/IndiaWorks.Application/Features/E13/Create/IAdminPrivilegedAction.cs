using System;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.Create;

/// <summary>
/// The privileged admin action executed by <see cref="AdminAuthorizationPolicyAndAuditWrapper"/>.
/// The wrapper never inspects the action payload; it only authorizes the caller and
/// records actor/reason/correlation around <see cref="ExecuteAsync"/>.
/// </summary>
public interface IAdminPrivilegedAction
{
    /// <summary>
    /// Executes the privileged action. On success the wrapper records an audit
    /// entry with outcome <c>Success</c>; on failure it records <c>Failure</c> with
    /// the stable execution error code.
    /// </summary>
    Task ExecuteAsync(CancellationToken cancellationToken = default);
}
