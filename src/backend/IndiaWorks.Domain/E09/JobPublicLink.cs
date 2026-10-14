using System;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Domain.E09;

/// <summary>
/// Stable public link with short code and optional SEO slug for job sharing and canonical URL discovery.
/// Primary key is JobPostingId (1:1 with JobPosting).
/// </summary>
public sealed class JobPublicLink
{
    public Guid JobPostingId { get; private set; }
    public string PublicCode { get; private set; } = default!;
    public string? Slug { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Navigation
    public JobPosting? JobPosting { get; private set; }

    private JobPublicLink() { }

    public static JobPublicLink Create(
        Guid jobPostingId,
        string publicCode,
        string? slug = null,
        bool isActive = true,
        DateTime? createdAt = null)
    {
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId cannot be empty.", nameof(jobPostingId));
        if (string.IsNullOrWhiteSpace(publicCode))
            throw new ArgumentException("PublicCode cannot be empty.", nameof(publicCode));

        return new JobPublicLink
        {
            JobPostingId = jobPostingId,
            PublicCode = publicCode.Trim(),
            Slug = string.IsNullOrWhiteSpace(slug) ? null : slug.Trim(),
            IsActive = isActive,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Activate()
    {
        IsActive = true;
    }
}
