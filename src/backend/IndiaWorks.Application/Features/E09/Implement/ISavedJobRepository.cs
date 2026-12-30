using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Application.Features.E09.Implement;

public interface ISavedJobRepository
{
    Task<Guid?> FindProfileIdAsync(Guid userAccountId, CancellationToken cancellationToken);
    Task<bool> IsOpenPostingAsync(Guid jobPostingId, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(SavedJob savedJob, CancellationToken cancellationToken);
    Task<bool> RemoveAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken cancellationToken);
    Task<IReadOnlyList<SavedJob>> GetByCandidateAsync(Guid candidateProfileId, int skip, int take, CancellationToken cancellationToken = default);
    Task<int> CountByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default);
}
