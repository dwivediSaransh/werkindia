using System;

namespace IndiaWorks.Domain.E12;

/// <summary>
/// Represents a product that can be purchased to promote a job posting.
/// Models placement type, duration, credit cost, bounded max boost, schedule and status.
/// </summary>
public sealed class PromotionProduct
{
    public Guid Id { get; private set; }
    public PlacementType PlacementType { get; private set; }
    public int Duration { get; private set; } // in days
    public decimal CreditCost { get; private set; }
    public int BoundedMaxBoost { get; private set; } // percentage or points?
    public DateTime? StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public PromotionStatus Status { get; private set; }

    // Navigation collections (if any)
    // For now, none

    private PromotionProduct()
    {
    }

    public static PromotionProduct Create(
        PlacementType placementType,
        int duration,
        decimal creditCost,
        int boundedMaxBoost,
        DateTime? startDate,
        DateTime? endDate,
        PromotionStatus status)
    {
        // Validation
        if (duration <= 0)
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive.");
        if (creditCost < 0)
            throw new ArgumentOutOfRangeException(nameof(creditCost), "Credit cost cannot be negative.");
        if (boundedMaxBoost < 0)
            throw new ArgumentOutOfRangeException(nameof(boundedMaxBoost), "Bounded max boost cannot be negative.");
        if (startDate.HasValue && endDate.HasValue && startDate > endDate)
            throw new ArgumentException("Start date must be before or equal to end date.");

        var now = DateTime.UtcNow;
        return new PromotionProduct
        {
            Id = Guid.NewGuid(),
            PlacementType = placementType,
            Duration = duration,
            CreditCost = creditCost,
            BoundedMaxBoost = boundedMaxBoost,
            StartDate = startDate,
            EndDate = endDate,
            Status = status
        };
    }
}