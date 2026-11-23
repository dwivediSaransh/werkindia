using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E04.Implement;

/// <summary>
/// Service for granting entitlements from add-on purchases.
/// </summary>
public interface IEntitlementGrantService
{
    /// <summary>
    /// Grants the entitlements specified in the metadata of a payment inbox.
    /// </summary>
    /// <param name="inboxId">The ID of the payment inbox record.</param>
    /// <param name="metadata">The metadata string containing the add-on purchase details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the entitlements were granted successfully.</returns>
    Task<bool> GrantEntitlementsFromMetadataAsync(
        Guid inboxId,
        string metadata,
        CancellationToken cancellationToken = default);
}