namespace IndiaWorks.Domain.E06;

/// <summary>
/// Candidate talent-pool discoverability, matching the approved GraphQL
/// <c>CandidateDiscoverability</c> contract (PRIVATE / APPLIED_JOBS_ONLY /
/// SEARCHABLE_VERIFIED_EMPLOYERS) and the approved
/// <c>CandidateProfile.DiscoverabilityStatus</c> column default of APPLIED_JOBS_ONLY.
///
/// This is the canonical discoverability concept: it is owned by <see cref="CandidateProfile"/>
/// and must never be duplicated as a parallel entity or enum. Values are explicitly non-zero so
/// the persisted value can never be confused with an unset default.
/// </summary>
public enum CandidateDiscoverability
{
    Private = 1,
    AppliedJobsOnly = 2,
    SearchableVerifiedEmployers = 3
}
