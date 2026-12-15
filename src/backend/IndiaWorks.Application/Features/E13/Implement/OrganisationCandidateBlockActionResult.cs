using IndiaWorks.Domain.E13;

namespace IndiaWorks.Application.Features.E13.Implement;

/// <summary>
/// Result of a block/unblock enforcement operation.
/// </summary>
public sealed record OrganisationCandidateBlockActionResult(
    bool IsSuccess,
    Guid? OrganisationId,
    Guid? CandidateProfileId,
    CandidateOrganisationBlockStatus? Status,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static OrganisationCandidateBlockActionResult Ok(
        Guid organisationId,
        Guid candidateProfileId,
        CandidateOrganisationBlockStatus status) =>
        new(true, organisationId, candidateProfileId, status);

    public static OrganisationCandidateBlockActionResult Fail(
        string errorCode,
        string errorMessage,
        Guid? organisationId = null,
        Guid? candidateProfileId = null,
        CandidateOrganisationBlockStatus? status = null) =>
        new(false, organisationId, candidateProfileId, status, errorCode, errorMessage);
}
