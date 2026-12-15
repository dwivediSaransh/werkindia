using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E07.Implement
{
    public interface ICandidateOccupationRepository
    {
        Task<IReadOnlyList<CandidateOccupation>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
