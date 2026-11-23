using IndiaWorks.Domain.E13;

namespace IndiaWorks.Application.Features.E13.Implement;

/// <summary>
/// Application-level repository for <see cref="CandidateOrganisationBlock"/>.
/// </summary>
public interface ICandidateOrganisationBlockRepository
{
    /// <summary>
    /// Returns the unique block record for the given candidate/organisation pair,
    /// or <c>null</c> when no record exists. The pair is unique (one row per
    /// (OrganisationId, CandidateProfileId)).
    /// </summary>
    Task<CandidateOrganisationBlock?> GetByOrganisationAndCandidateAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default);

    Task AddAsync(CandidateOrganisationBlock block, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
