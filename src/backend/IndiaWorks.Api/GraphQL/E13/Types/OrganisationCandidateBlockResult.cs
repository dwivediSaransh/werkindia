using HotChocolate.Types;

namespace IndiaWorks.Api.GraphQL.E13.Types;

/// <summary>
/// Transport payload for the blockCandidate mutation (IW8-247).
///
/// The application result (OrganisationCandidateBlockActionResult) keeps the
/// domain enum (CandidateOrganisationBlockStatus) for the application layer,
/// while the GraphQL payload exposes the block status as a deterministic,
/// product-facing display string ("Active"/"Inactive"). Enum values are
/// serialised by the GraphQL runtime in upper-case, so the display string is
/// mapped here instead of exposing the enum directly.
/// </summary>
public sealed class OrganisationCandidateBlockResult
{
    public bool IsSuccess { get; set; }
    public Guid? OrganisationId { get; set; }
    public Guid? CandidateProfileId { get; set; }
    public string? Status { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}
