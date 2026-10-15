using System;

namespace IndiaWorks.Application.Features.E11.Implement;

/// <summary>
/// Command to rebuild candidate search projections.
/// </summary>
public sealed record RebuildCandidateSearchProjectionsCommand(
    DateTime? WatermarkSinceUtc = null,
    bool TruncateBeforeRebuild = true,
    int BatchSize = 250);

/// <summary>
/// Result of rebuilding candidate search projections.
/// </summary>
public sealed record RebuildCandidateSearchProjectionsResult(
    bool IsSuccess,
    int TotalProcessed,
    int TotalProjected,
    DateTime WatermarkUtc,
    TimeSpan Elapsed,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static RebuildCandidateSearchProjectionsResult Success(int processed, int projected, DateTime watermark, TimeSpan elapsed) =>
        new(true, processed, projected, watermark, elapsed);

    public static RebuildCandidateSearchProjectionsResult Failure(string errorCode, string errorMessage) =>
        new(false, 0, 0, DateTime.UtcNow, TimeSpan.Zero, errorCode, errorMessage);
}