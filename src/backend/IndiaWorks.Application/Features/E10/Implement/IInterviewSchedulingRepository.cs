using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IInterviewSchedulingRepository
{
    Task<Interview?> GetByIdAsync(Guid interviewId, CancellationToken ct = default);
    Task<IReadOnlyList<Interview>> GetByApplicationIdAsync(Guid applicationId, CancellationToken ct = default);
    Task<IReadOnlyList<Interview>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken ct = default);
    Task<CandidateApplication?> GetApplicationWithJobAsync(Guid applicationId, CancellationToken ct = default);
    Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default);
    Task AddAsync(Interview interview, CancellationToken ct = default);
    Task UpdateAsync(Interview interview, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
