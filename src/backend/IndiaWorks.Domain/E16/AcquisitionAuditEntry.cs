namespace IndiaWorks.Domain.E16;

/// <summary>
/// Minimal, PII-free audit event for acquisition intake, access and retention actions.
/// Reason and ErrorCode are stable machine-readable codes; raw contact values are never
/// written here.
/// </summary>
public sealed class AcquisitionAuditEntry
{
    public Guid Id { get; private set; }
    public Guid? LeadId { get; private set; }
    public string EventType { get; private set; } = default!;
    public string ActorType { get; private set; } = default!;
    public string? ActorId { get; private set; }
    public string? Reason { get; private set; }
    public string? CorrelationId { get; private set; }
    public string Outcome { get; private set; } = default!;
    public string? ErrorCode { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private AcquisitionAuditEntry()
    {
    }

    public static AcquisitionAuditEntry Create(
        Guid? leadId,
        string eventType,
        string actorType,
        string? actorId,
        string? reason,
        string? correlationId,
        string outcome,
        string? errorCode,
        DateTime occurredAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType, nameof(eventType));
        ArgumentException.ThrowIfNullOrWhiteSpace(actorType, nameof(actorType));
        ArgumentException.ThrowIfNullOrWhiteSpace(outcome, nameof(outcome));
        if (occurredAt == default)
            throw new ArgumentException("OccurredAt must be supplied.", nameof(occurredAt));

        return new AcquisitionAuditEntry
        {
            Id = Guid.NewGuid(),
            LeadId = leadId,
            EventType = eventType.Trim(),
            ActorType = actorType.Trim(),
            ActorId = string.IsNullOrWhiteSpace(actorId) ? null : actorId.Trim(),
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            CorrelationId = string.IsNullOrWhiteSpace(correlationId) ? null : correlationId.Trim(),
            Outcome = outcome.Trim(),
            ErrorCode = string.IsNullOrWhiteSpace(errorCode) ? null : errorCode.Trim(),
            OccurredAt = occurredAt
        };
    }
}
