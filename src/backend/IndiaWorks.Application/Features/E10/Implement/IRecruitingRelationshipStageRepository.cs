using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IRecruitingRelationshipStageRepository
{
    Task<EmployerCandidateRelationship?> GetRelationshipAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken ct = default);

    Task<bool> CandidateExistsAsync(
        Guid candidateProfileId,
        CancellationToken ct = default);

    Task<JobPosting?> GetJobPostingAsync(
        Guid jobPostingId,
        CancellationToken ct = default);

    Task<bool> IsUserOrganisationMemberAsync(
        Guid organisationId,
        Guid userAccountId,
        CancellationToken ct = default);

    Task SaveRelationshipAsync(
        EmployerCandidateRelationship relationship,
        bool isNew,
        CancellationToken ct = default);
}
