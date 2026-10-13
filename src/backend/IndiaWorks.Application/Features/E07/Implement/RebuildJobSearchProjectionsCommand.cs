using System;

namespace IndiaWorks.Application.Features.E07.Implement;

public sealed record RebuildJobSearchProjectionsCommand(
    DateTime? WatermarkSinceUtc = null,
    bool TruncateBeforeRebuild = true,
    int BatchSize = 250
);

public sealed record RebuildJobSearchProjectionsResult(
    bool IsSuccess,
    int TotalProcessed,
    int TotalProjected,
    DateTime WatermarkUtc,
    TimeSpan Elapsed,
    string? ErrorCode = null,
    string? ErrorMessage = null
)
{
    public static RebuildJobSearchProjectionsResult Success(int processed, int projected, DateTime watermark, TimeSpan elapsed) =>
        new(true, processed, projected, watermark, elapsed);

    public static RebuildJobSearchProjectionsResult Failure(string errorCode, string errorMessage) =>
        new(false, 0, 0, DateTime.UtcNow, TimeSpan.Zero, errorCode, errorMessage);
}
