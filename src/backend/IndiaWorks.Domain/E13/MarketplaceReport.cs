using System;
using IndiaWorks.Domain.E01;

namespace IndiaWorks.Domain.E13;

/// <summary>
/// Represents a marketplace report submitted for moderation.
/// A report targets a job posting, organisation, or candidate and carries the reason,
/// optional detail, the reporter, and the moderation state including the resolution.
/// </summary>
public sealed class MarketplaceReport
{
    public Guid Id { get; private set; }
    public string TargetType { get; private set; } = string.Empty;
    public string TargetId { get; private set; } = string.Empty;
    public string ReasonCode { get; private set; } = string.Empty;
    public string? Details { get; private set; }
    public Guid? ReporterUserId { get; private set; }
    public MarketplaceReportStatus Status { get; private set; }
    public string? Resolution { get; private set; }
    public DateTime? ResolutionAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Audit relationship: who reported the target (Restrict keeps history intact).
    public UserAccount? ReporterUserAccount { get; private set; }

    private MarketplaceReport()
    {
    }

    public static MarketplaceReport Create(
        string targetType,
        string targetId,
        string reasonCode,
        string? details,
        Guid? reporterUserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetType);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reasonCode);

        return new MarketplaceReport
        {
            Id = Guid.NewGuid(),
            TargetType = targetType.Trim().ToUpperInvariant(),
            TargetId = targetId.Trim(),
            ReasonCode = reasonCode.Trim().ToUpperInvariant(),
            Details = details?.Trim(),
            ReporterUserId = reporterUserId,
            Status = MarketplaceReportStatus.Submitted,
            Resolution = null,
            ResolutionAt = null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
    }

    /// <summary>
    /// Advance the report to the resolved moderation state and record the resolution.
    /// </summary>
    public void Resolve(string? resolutionReason, DateTime? resolutionAt = null)
    {
        Status = MarketplaceReportStatus.Resolved;
        Resolution = resolutionReason;
        ResolutionAt = resolutionAt;
        UpdatedAt = DateTime.UtcNow;
    }
}
