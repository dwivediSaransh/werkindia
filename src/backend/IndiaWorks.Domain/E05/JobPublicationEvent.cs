namespace IndiaWorks.Domain.E05;

/// <summary>
/// Represents a job publication event that tracks a status transition.
/// </summary>
public sealed class JobPublicationEvent
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public JobPublicationEventType EventType { get; private set; }
    public DateTime OccurredOn { get; private set; }

    private JobPublicationEvent() { }

    public static JobPublicationEvent Create(Guid jobPostingId, JobPublicationEventType eventType)
    {
        return new JobPublicationEvent
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            EventType = eventType,
            OccurredOn = DateTime.UtcNow
        };
    }
}