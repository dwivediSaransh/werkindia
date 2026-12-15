using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Synchronize;

public interface IApplicationCrmSynchronizationRepository
{
    Task<CandidateApplication?> GetApplicationWithEventsAndJobAsync(Guid applicationId, CancellationToken ct = default);
    Task<EmployerCandidateRelationship?> GetRelationshipAsync(Guid organisationId, Guid candidateProfileId, CancellationToken ct = default);
    Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default);
    Task AddRelationshipAsync(EmployerCandidateRelationship relationship, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
