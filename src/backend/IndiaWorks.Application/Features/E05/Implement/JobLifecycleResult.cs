using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Result of a job lifecycle action.
/// </summary>
public sealed record JobLifecycleResult(
    bool IsSuccess,
    Guid? JobPostingId,
    DraftStatus? NewStatus,
    JobPublicationEventType? EventType,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static JobLifecycleResult Ok(
        Guid jobPostingId,
        DraftStatus newStatus,
        JobPublicationEventType eventType) =>
        new(true, jobPostingId, newStatus, eventType);

    public static JobLifecycleResult Fail(
        string errorCode,
        string errorMessage,
        Guid? jobPostingId = null) =>
        new(false, jobPostingId, null, null, errorCode, errorMessage);
}
