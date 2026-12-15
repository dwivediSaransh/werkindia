using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Application.Features.E09.Implement;

public interface ISavedJobRepository
{
    Task<bool> ExistsAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken cancellationToken = default);
    Task<SavedJob?> GetAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken cancellationToken = default);
    Task AddAsync(SavedJob savedJob, CancellationToken cancellationToken = default);
    Task RemoveAsync(SavedJob savedJob, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SavedJob>> GetByCandidateAsync(Guid candidateProfileId, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default);
}
