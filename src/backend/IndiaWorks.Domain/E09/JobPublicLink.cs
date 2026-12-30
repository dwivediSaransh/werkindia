using System;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Domain.E09;

/// <summary>
/// Stable public link with short code and optional SEO slug for job sharing and canonical URL discovery.
/// Primary key is JobPostingId (1:1 with JobPosting).
/// </summary>
public sealed class JobPublicLink
{
    public const int PublicCodeMaxLength = 32;
    public const int SlugMaxLength = 220;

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
        var code = publicCode?.Trim();
        if (string.IsNullOrEmpty(code) || code.Length > PublicCodeMaxLength ||
            code.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not '-' and not '_'))
            throw new ArgumentException("Public code must be a URL-safe code within the supported length.", nameof(publicCode));

        var slugValue = string.IsNullOrWhiteSpace(slug) ? null : slug.Trim();
        if (slugValue is not null && (slugValue.Length > SlugMaxLength || slugValue is "." or ".." ||
            slugValue.Any(character => char.IsWhiteSpace(character) || char.IsControl(character) ||
                character is '/' or '\\' or '?' or '#' or '%')))
            throw new ArgumentException("Slug must be one URL path segment within the supported length.", nameof(slug));

        return new JobPublicLink
        {
            JobPostingId = jobPostingId,
            PublicCode = code,
            Slug = slugValue,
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
