using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Result of recording a job publication event.
/// </summary>
public sealed record RecordJobPublicationEventResult(
    bool IsSuccess,
    Guid? EventId,
    Guid? JobPostingId,
    JobPublicationEventType? EventType,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static RecordJobPublicationEventResult Ok(
        Guid eventId,
        Guid jobPostingId,
        JobPublicationEventType eventType) =>
        new(true, eventId, jobPostingId, eventType);

    public static RecordJobPublicationEventResult Fail(
        string errorCode,
        string errorMessage,
        Guid? jobPostingId = null) =>
        new(false, null, jobPostingId, null, errorCode, errorMessage);
}
