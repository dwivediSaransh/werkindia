using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Application.Features.E08.Implement;

public interface ICandidateApplicationRepository
{
    Task<CandidateApplication?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<CandidateApplication?> GetByCandidateAndJobAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default);
    Task<bool> HasAppliedAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default);
    Task<IReadOnlyList<CandidateApplication>> GetByCandidateProfileIdAsync(Guid candidateProfileId, int skip, int take, CancellationToken ct = default);
    Task<int> CountByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default);
    Task AddAsync(CandidateApplication application, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
