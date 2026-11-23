namespace IndiaWorks.Domain.E05;

/// <summary>
/// Types of job publication events that track status transitions.
/// </summary>
public enum JobPublicationEventType
{
    Publish,
    Pause,
    Resume,
    Refresh,
    Close,
    Fill,
    Expire
}