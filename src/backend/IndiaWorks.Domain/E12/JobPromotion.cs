using System;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Domain.E12;

/// <summary>
/// Represents the promotion of a job posting using a promotion product.
/// </summary>
public sealed class JobPromotion
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public Guid PromotionProductId { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public PromotionStatus Status { get; private set; }

    // Navigation
    public PromotionProduct? PromotionProduct { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    private JobPromotion()
    {
    }

    public static JobPromotion Create(
        Guid jobPostingId,
        Guid promotionProductId,
        DateTime startDate,
        DateTime endDate,
        PromotionStatus status)
    {
        // Validation
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("Job posting ID must be provided.", nameof(jobPostingId));
        if (promotionProductId == Guid.Empty)
            throw new ArgumentException("Promotion product ID must be provided.", nameof(promotionProductId));
        if (startDate > endDate)
            throw new ArgumentException("Start date must be before or equal to end date.");

        var now = DateTime.UtcNow;
        return new JobPromotion
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            PromotionProductId = promotionProductId,
            StartDate = startDate,
            EndDate = endDate,
            Status = status
        };
    }
}