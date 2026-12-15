using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E14.Implement;

namespace IndiaWorks.Application.Features.E14.Implement;

/// <summary>
/// Data port for querying employer funnel aggregate counts (IW8-255).
/// Implementations are thread-safe and execute read-only projections over the
/// existing normalised entities; they never add new tables or concepts.
/// </summary>
public interface IEmployerFunnelAggregateRepository
{
    /// <summary>
    /// Returns the employer funnel aggregate for the given organisation.
    /// </summary>
    /// <param name="organisationId">The organisation the funnel belongs to. Must not be empty.</param>
    /// <param name="sinceUtc">Optional inclusive start of the reporting window.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<EmployerFunnelAggregateQueryResult> GetFunnelAggregatesAsync(
        Guid organisationId,
        DateTime? sinceUtc,
        CancellationToken ct = default);
}
