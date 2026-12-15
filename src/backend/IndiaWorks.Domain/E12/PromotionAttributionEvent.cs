using System;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E12;

/// <summary>
/// Tracks promotional attribution events (impression, click, view, apply, contact)
/// without changing canonical application source history. Contains no contact PII.
/// </summary>
public sealed class PromotionAttributionEvent
{
    public Guid Id { get; private set; }
    public Guid JobPromotionId { get; private set; }
    public Guid? CandidateProfileId { get; private set; }
    public PromotionAttributionEventType EventType { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public Guid? SessionId { get; private set; }

    // Navigations
    public JobPromotion? JobPromotion { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    private PromotionAttributionEvent() { }

    public static PromotionAttributionEvent Create(
        Guid jobPromotionId,
        PromotionAttributionEventType eventType,
        Guid? candidateProfileId = null,
        Guid? sessionId = null,
        DateTime? occurredAt = null)
    {
        if (jobPromotionId == Guid.Empty)
            throw new ArgumentException("JobPromotionId must be provided.", nameof(jobPromotionId));

        if (!Enum.IsDefined(typeof(PromotionAttributionEventType), eventType))
            throw new ArgumentException("Invalid PromotionAttributionEventType.", nameof(eventType));

        return new PromotionAttributionEvent
        {
            Id = Guid.NewGuid(),
            JobPromotionId = jobPromotionId,
            EventType = eventType,
            CandidateProfileId = candidateProfileId,
            SessionId = sessionId,
            OccurredAt = occurredAt ?? DateTime.UtcNow
        };
    }
}
