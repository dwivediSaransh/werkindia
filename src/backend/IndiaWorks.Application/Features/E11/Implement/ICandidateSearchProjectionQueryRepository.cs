using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E11;

namespace IndiaWorks.Application.Features.E11.Implement;

/// <summary>
/// Query repository for candidate search projections.
/// </summary>
public interface ICandidateSearchProjectionQueryRepository
{
    Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(CancellationToken cancellationToken = default);
}