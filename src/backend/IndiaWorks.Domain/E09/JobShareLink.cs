using System;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E09;

/// <summary>
/// Attributed share link for WhatsApp, Facebook, Telegram, or native link sharing.
/// Tracks sharing candidate (if authenticated), channel, and cryptographic attribution hash.
/// </summary>
public sealed class JobShareLink
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public Guid? CandidateProfileId { get; private set; }
    public string Channel { get; private set; } = default!;
    public byte[] AttributionTokenHash { get; private set; } = default!;
    public DateTime CreatedAt { get; private set; }
    public bool IsRevoked { get; private set; }

    // Navigations
    public JobPosting? JobPosting { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    private JobShareLink() { }

    public static JobShareLink Create(
        Guid jobPostingId,
        string channel,
        byte[] attributionTokenHash,
        Guid? candidateProfileId = null,
        DateTime? createdAt = null)
    {
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId cannot be empty.", nameof(jobPostingId));
        if (string.IsNullOrWhiteSpace(channel))
            throw new ArgumentException("Channel cannot be empty.", nameof(channel));
        if (attributionTokenHash == null || attributionTokenHash.Length == 0)
            throw new ArgumentException("AttributionTokenHash cannot be empty.", nameof(attributionTokenHash));

        return new JobShareLink
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            CandidateProfileId = candidateProfileId,
            Channel = channel.Trim().ToUpperInvariant(),
            AttributionTokenHash = attributionTokenHash,
            CreatedAt = createdAt ?? DateTime.UtcNow,
            IsRevoked = false
        };
    }

    public void Revoke()
    {
        IsRevoked = true;
    }
}
