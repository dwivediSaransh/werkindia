using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;

namespace IndiaWorks.Application.Features.E11.Implement;

/// <summary>
/// Repository for querying candidate source aggregates and writing candidate search projections.
/// </summary>
public interface ICandidateSearchProjectionWriteRepository
{
    /// <summary>
    /// Loads candidate profiles for rebuilding search projections, optionally filtered by watermark.
    /// </summary>
    Task<IReadOnlyList<CandidateProfile>> GetCandidateProfilesAsync(
        DateTime? sinceUtc = null,
        int limit = 1000,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Truncates the candidate search projection table and related facet bridges.
    /// </summary>
    Task TruncateAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a range of candidate search projections.
    /// </summary>
    Task AddRangeAsync(
        IReadOnlyList<CandidateSearchProjection> projections,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all candidate search projections for verification/querying.
    /// </summary>
    Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves changes to the database.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}