using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IRecruiterOwnerAssignmentRepository
{
    Task<EmployerCandidateRelationship?> GetRelationshipAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken ct = default);

    Task<OrganisationMembership?> GetMembershipAsync(
        Guid organisationId,
        Guid userAccountId,
        CancellationToken ct = default);

    Task<IReadOnlyList<EmployerCandidateRelationship>> GetRelationshipsByOwnerAsync(
        Guid organisationId,
        Guid ownerUserAccountId,
        CancellationToken ct = default);

    Task SaveRelationshipAsync(
        EmployerCandidateRelationship relationship,
        CancellationToken ct = default);

    Task SaveRelationshipsAsync(
        IEnumerable<EmployerCandidateRelationship> relationships,
        CancellationToken ct = default);
}
