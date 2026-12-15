using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Compensation package for a job posting. Supports INR and other currencies,
/// pay frequency, fixed/gross/in-hand ranges, and bonus/incentive/commission components.
/// One package per JobPosting; owned by the JobPosting aggregate.
/// </summary>
public sealed class CompensationPackage
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public CurrencyCode Currency { get; private set; }
    public PayFrequency PayFrequency { get; private set; }
    public decimal? FixedGrossAmount { get; private set; }
    public decimal? GrossMinAmount { get; private set; }
    public decimal? GrossMaxAmount { get; private set; }
    public decimal? InHandAmount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation
    public JobPosting? JobPosting { get; private set; }

    private CompensationPackage() { }

    public static CompensationPackage Create(
        Guid jobPostingId,
        CurrencyCode currency,
        PayFrequency payFrequency,
        decimal? fixedGrossAmount = null,
        decimal? grossMinAmount = null,
        decimal? grossMaxAmount = null,
        decimal? inHandAmount = null)
    {
        if (fixedGrossAmount.HasValue && fixedGrossAmount.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(fixedGrossAmount), "Fixed gross amount must be non-negative.");
        if (grossMinAmount.HasValue && grossMaxAmount.HasValue && grossMinAmount > grossMaxAmount)
            throw new ArgumentException("Gross min cannot exceed gross max.");
        if (inHandAmount.HasValue && inHandAmount.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(inHandAmount), "In-hand amount must be non-negative.");

        return new CompensationPackage
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            Currency = currency,
            PayFrequency = payFrequency,
            FixedGrossAmount = fixedGrossAmount,
            GrossMinAmount = grossMinAmount,
            GrossMaxAmount = grossMaxAmount,
            InHandAmount = inHandAmount,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    public void Update(
        CurrencyCode currency,
        PayFrequency payFrequency,
        decimal? fixedGrossAmount,
        decimal? grossMinAmount,
        decimal? grossMaxAmount,
        decimal? inHandAmount)
    {
        if (fixedGrossAmount.HasValue && fixedGrossAmount.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(fixedGrossAmount), "Fixed gross amount must be non-negative.");
        if (grossMinAmount.HasValue && grossMaxAmount.HasValue && grossMinAmount > grossMaxAmount)
            throw new ArgumentException("Gross min cannot exceed gross max.");
        if (inHandAmount.HasValue && inHandAmount.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(inHandAmount), "In-hand amount must be non-negative.");

        Currency = currency;
        PayFrequency = payFrequency;
        FixedGrossAmount = fixedGrossAmount;
        GrossMinAmount = grossMinAmount;
        GrossMaxAmount = grossMaxAmount;
        InHandAmount = inHandAmount;
        UpdatedAt = DateTime.UtcNow;
    }
}