using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Links a job posting to a benefit type with optional detail text.
/// A job may advertise multiple benefits; each benefit instance is tracked separately.
/// </summary>
public sealed class JobBenefit
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public Guid BenefitTypeId { get; private set; }
    public string? Details { get; private set; } // e.g. PF contribution %, eligibility notes
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation
    public JobPosting? JobPosting { get; private set; }
    public BenefitType? BenefitType { get; private set; }

    private JobBenefit() { }

    public static JobBenefit Create(
        Guid jobPostingId,
        Guid benefitTypeId,
        string? details = null)
    {
        return new JobBenefit
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            BenefitTypeId = benefitTypeId,
            Details = details?.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    public void Update(string? details)
    {
        Details = details?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }
}
