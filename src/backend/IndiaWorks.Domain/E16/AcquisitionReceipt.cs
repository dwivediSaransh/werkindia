namespace IndiaWorks.Domain.E16;

/// <summary>
/// Server-owned provider receipt used for idempotent deduplication. The unique
/// (SourceAccountId, SourceEventId) pair is the deduplication key; a lead is never created
/// twice for the same provider event, including when concurrent deliveries race.
/// </summary>
public sealed class AcquisitionReceipt
{
    public Guid Id { get; private set; }
    public string SourceAccountId { get; private set; } = default!;
    public string SourceEventId { get; private set; } = default!;
    public Guid? LeadId { get; private set; }
    public AcquisitionReceiptOutcome Outcome { get; private set; }
    public string PayloadHash { get; private set; } = default!;
    public string? CorrelationId { get; private set; }
    public DateTime ReceivedAt { get; private set; }

    private AcquisitionReceipt()
    {
    }

    public static AcquisitionReceipt Create(
        string sourceAccountId,
        string sourceEventId,
        Guid? leadId,
        AcquisitionReceiptOutcome outcome,
        string payloadHash,
        string? correlationId,
        DateTime receivedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceAccountId, nameof(sourceAccountId));
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceEventId, nameof(sourceEventId));
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadHash, nameof(payloadHash));
        if (!Enum.IsDefined(outcome))
            throw new ArgumentOutOfRangeException(nameof(outcome), $"'{outcome}' is not a supported receipt outcome.");
        if (receivedAt == default)
            throw new ArgumentException("ReceivedAt must be supplied.", nameof(receivedAt));

        return new AcquisitionReceipt
        {
            Id = Guid.NewGuid(),
            SourceAccountId = sourceAccountId.Trim(),
            SourceEventId = sourceEventId.Trim(),
            LeadId = leadId,
            Outcome = outcome,
            PayloadHash = payloadHash.Trim(),
            CorrelationId = string.IsNullOrWhiteSpace(correlationId) ? null : correlationId.Trim(),
            ReceivedAt = receivedAt
        };
    }
}
