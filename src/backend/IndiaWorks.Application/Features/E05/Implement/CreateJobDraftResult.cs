using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
///Result of creating a new JobPosting draft.
/// </summary>
public sealed record CreateJobDraftResult(
    bool IsSuccess,
    Guid? JobPostingId,
    string? Title,
    DraftStatus? Status,
    Guid? OrganisationId,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    string? ErrorField = null)
{
    public static CreateJobDraftResult Ok(
        Guid jobPostingId,
        string title,
        DraftStatus status,
        Guid organisationId) =>
        new(true, jobPostingId, title, status, organisationId);

    public static CreateJobDraftResult Fail(
        string errorCode,
        string errorMessage,
        Guid? organisationId = null,
        string? errorField = null) =>
        new(false, null, null, null, organisationId, errorCode, errorMessage, errorField);
}
