using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E15.Implement;

/// <summary>
/// Batching query contract for employer-candidate relationships.
///
/// Relationship-heavy GraphQL resolvers must not issue one database query per
/// candidate. This contract returns a batch of <see cref="EmployerCandidateRelationship"/>
/// records keyed by (organisationId, candidateProfileId) in a single load.
/// </summary>
public interface IEmployerCandidateRelationshipQueryRepository
{
    /// <summary>
    /// Loads relationships for the supplied keys in ONE database query.
    /// </summary>
    Task<IReadOnlyDictionary<RelationshipKey, EmployerCandidateRelationship>> GetRelationshipsAsync(
        IEnumerable<RelationshipKey> keys,
        CancellationToken ct = default);
}

/// <summary>
/// Composite key used to batch relationship loads by organisation and candidate.
/// </summary>
public readonly record struct RelationshipKey(Guid OrganisationId, Guid CandidateProfileId);
