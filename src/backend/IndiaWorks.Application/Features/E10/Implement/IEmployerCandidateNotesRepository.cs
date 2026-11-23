using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IEmployerCandidateNotesRepository
{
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

    Task<IReadOnlyList<EmployerCandidateNote>> GetNotesAsync(
        Guid relationshipId,
        CancellationToken ct = default);

    Task SaveNoteAsync(
        EmployerCandidateRelationship relationship,
        EmployerCandidateNote note,
        CancellationToken ct = default);
}
