namespace IndiaWorks.Domain.E14;

/// <summary>
/// Records a job impression when a candidate or guest views a job in feed, search, alert, share, or promotion.
/// Contains no candidate contact PII.
/// </summary>
public sealed class JobImpression
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public JobImpressionSource Source { get; private set; }
    public Guid? CandidateProfileId { get; private set; }
    public Guid? SessionId { get; private set; }
    public Guid? SearchRequestId { get; private set; }
    public int? Position { get; private set; }
    public Guid? PromotionId { get; private set; }
    public DateTime ImpressedAt { get; private set; }

    private JobImpression() { }

    public static JobImpression Create(
        Guid jobPostingId,
        JobImpressionSource source,
        Guid? candidateProfileId = null,
        Guid? sessionId = null,
        Guid? searchRequestId = null,
        int? position = null,
        Guid? promotionId = null,
        DateTime? impressedAt = null)
    {
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId must not be empty.", nameof(jobPostingId));

        if (position.HasValue && position.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(position), "Position cannot be negative.");

        return new JobImpression
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            Source = source,
            CandidateProfileId = candidateProfileId,
            SessionId = sessionId,
            SearchRequestId = searchRequestId,
            Position = position,
            PromotionId = promotionId,
            ImpressedAt = impressedAt ?? DateTime.UtcNow
        };
    }
}
