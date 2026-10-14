using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Application.Features.E08.Implement;

public interface IJobContactPolicyRepository
{
    Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default);
    Task<JobContactWindow?> GetContactWindowAsync(Guid jobPostingId, CancellationToken ct = default);
    Task<bool> HasActiveApplicationAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default);
    Task<bool> IsCandidateOrEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken ct = default);
    Task RecordContactEventAsync(CandidateContactEvent contactEvent, CancellationToken ct = default);
}
