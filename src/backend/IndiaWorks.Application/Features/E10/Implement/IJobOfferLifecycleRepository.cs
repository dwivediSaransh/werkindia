using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IJobOfferLifecycleRepository
{
    Task<JobOffer?> GetByIdAsync(Guid offerId, CancellationToken ct = default);
    Task<IReadOnlyList<JobOffer>> GetByApplicationIdAsync(Guid applicationId, CancellationToken ct = default);
    Task<IReadOnlyList<JobOffer>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken ct = default);
    Task<CandidateApplication?> GetApplicationWithJobAsync(Guid applicationId, CancellationToken ct = default);
    Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default);
    Task AddAsync(JobOffer offer, CancellationToken ct = default);
    Task UpdateAsync(JobOffer offer, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
