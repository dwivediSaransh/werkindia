using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IJobApplicantsQueryRepository
{
    Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default);
    Task<int> CountApplicationsByJobAsync(Guid jobPostingId, string? status = null, string? stage = null, Guid? organisationId = null, CancellationToken ct = default);
    Task<IReadOnlyList<CandidateApplication>> GetApplicationsByJobAsync(Guid jobPostingId, int skip, int take, string? status = null, string? stage = null, Guid? organisationId = null, CancellationToken ct = default);
    Task<IReadOnlySet<Guid>> GetUnlockedCandidateIdsAsync(Guid organisationId, IEnumerable<Guid> candidateProfileIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, EmployerCandidateRelationship>> GetRelationshipsAsync(Guid organisationId, IEnumerable<Guid> candidateProfileIds, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, (string? Phone, string? Email)>> GetUserContactDetailsAsync(IEnumerable<Guid> userAccountIds, CancellationToken ct = default);
}
