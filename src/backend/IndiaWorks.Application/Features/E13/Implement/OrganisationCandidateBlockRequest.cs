using IndiaWorks.Domain.E13;

namespace IndiaWorks.Application.Features.E13.Implement;

/// <summary>
/// Request for the block/unblock enforcement service.
/// </summary>
/// <param name="CallerUserAccountId">Authenticated actor (organisation admin).</param>
/// <param name="OrganisationId">Target organisation (the block boundary).</param>
/// <param name="CandidateProfileId">Target candidate profile.</param>
/// <param name="Action">Block or Unblock.</param>
/// <param name="Reason">Optional audit note (max 2000 characters).</param>
public sealed record OrganisationCandidateBlockRequest(
    Guid CallerUserAccountId,
    Guid OrganisationId,
    Guid CandidateProfileId,
    OrganisationCandidateBlockAction Action,
    string? Reason = null);
