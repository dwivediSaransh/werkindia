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
    public const int ChannelMaxLength = 20;
    public const int AttributionHashLength = 32;

    private byte[] _attributionTokenHash = [];

    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public Guid? CandidateProfileId { get; private set; }
    public string Channel { get; private set; } = default!;
    public byte[] AttributionTokenHash
    {
        get => _attributionTokenHash.ToArray();
        private set => _attributionTokenHash = value;
    }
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
        if (!IsValidChannel(channel))
            throw new ArgumentException("Channel must be a valid channel code.", nameof(channel));
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("Candidate profile ID cannot be empty.", nameof(candidateProfileId));
        ArgumentNullException.ThrowIfNull(attributionTokenHash);
        if (attributionTokenHash.Length != AttributionHashLength)
            throw new ArgumentException("The attribution hash has an invalid length.", nameof(attributionTokenHash));

        return new JobShareLink
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            CandidateProfileId = candidateProfileId,
            Channel = channel.Trim().ToUpperInvariant(),
            AttributionTokenHash = attributionTokenHash.ToArray(),
            CreatedAt = createdAt ?? DateTime.UtcNow,
            IsRevoked = false
        };
    }

    public static bool IsValidChannel(string? channel)
    {
        var code = channel?.Trim();
        return !string.IsNullOrEmpty(code) && code.Length <= ChannelMaxLength &&
            code.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
    }

    public void Revoke()
    {
        IsRevoked = true;
    }
}
