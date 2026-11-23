using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// A single entry in the job publication history.
/// </summary>
public sealed record JobPublicationHistoryEntry(
    Guid EventId,
    Guid JobPostingId,
    JobPublicationEventType EventType,
    DateTime OccurredOn);

/// <summary>
/// Result of retrieving the publication history for a job posting.
/// </summary>
public sealed record GetJobPublicationHistoryResult(
    bool IsSuccess,
    Guid? JobPostingId,
    IReadOnlyList<JobPublicationHistoryEntry>? History,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static GetJobPublicationHistoryResult Ok(
        Guid jobPostingId,
        IReadOnlyList<JobPublicationHistoryEntry> history) =>
        new(true, jobPostingId, history);

    public static GetJobPublicationHistoryResult Fail(
        string errorCode,
        string errorMessage,
        Guid? jobPostingId = null) =>
        new(false, jobPostingId, null, errorCode, errorMessage);
}
