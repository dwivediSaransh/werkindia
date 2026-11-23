using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IEmployerCandidateTagsRepository
{
    Task<EmployerCandidateTag?> GetTagByIdAsync(
        Guid tagId,
        CancellationToken ct = default);

    Task<EmployerCandidateTag?> GetTagByNameAsync(
        Guid organisationId,
        string name,
        CancellationToken ct = default);

    Task<IReadOnlyList<EmployerCandidateTag>> GetTagsByOrganisationAsync(
        Guid organisationId,
        CancellationToken ct = default);

    Task<EmployerCandidateRelationship?> GetRelationshipByIdAsync(
        Guid relationshipId,
        CancellationToken ct = default);

    Task<EmployerCandidateRelationship?> GetRelationshipAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken ct = default);

    Task<OrganisationMembership?> GetMembershipAsync(
        Guid organisationId,
        Guid userAccountId,
        CancellationToken ct = default);

    Task SaveTagAsync(
        EmployerCandidateTag tag,
        CancellationToken ct = default);

    Task SaveRelationshipAssignmentAsync(
        EmployerCandidateRelationship relationship,
        EmployerCandidateTagAssignment assignment,
        CancellationToken ct = default);

    Task RemoveRelationshipAssignmentAsync(
        EmployerCandidateRelationship relationship,
        Guid tagId,
        CancellationToken ct = default);
}
