using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Request to record a job publication event.
/// </summary>
public sealed record RecordJobPublicationEventRequest(
    Guid JobPostingId,
    JobPublicationEventType EventType);
