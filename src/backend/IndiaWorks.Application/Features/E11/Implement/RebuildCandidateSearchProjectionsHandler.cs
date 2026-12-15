using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E11;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E11.Implement;

/// <summary>
/// Handles full or incremental truncation and rebuild of candidate search projections
/// with structured progress logging, watermark tracking, and strict exclusion of contact PII.
/// </summary>
public sealed class RebuildCandidateSearchProjectionsHandler(
    ICandidateSearchProjectionWriteRepository repository,
    ILogger<RebuildCandidateSearchProjectionsHandler> logger)
{
    public async Task<RebuildCandidateSearchProjectionsResult> HandleAsync(
        RebuildCandidateSearchProjectionsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.BatchSize < 0)
        {
            logger.LogWarning("Rebuild candidate search projections rejected: BatchSize cannot be negative.");
            return RebuildCandidateSearchProjectionsResult.Failure(
                CandidateSearchErrorCodes.ValidationFailed,
                "Batch size cannot be negative.");
        }

        var startTime = DateTime.UtcNow;
        var watermark = command.WatermarkSinceUtc ?? DateTime.MinValue;

        logger.LogInformation(
            "Starting candidate search projection rebuild. Watermark: {Watermark}, Truncate: {Truncate}",
            watermark, command.TruncateBeforeRebuild);

        if (command.TruncateBeforeRebuild)
        {
            await repository.TruncateAsync(cancellationToken);
            logger.LogInformation("Truncated existing candidate search projection table.");
        }

        var batchLimit = command.BatchSize > 0 ? command.BatchSize : 250;
        var profiles = await repository.GetCandidateProfilesAsync(
            command.WatermarkSinceUtc,
            batchLimit,
            cancellationToken);

        int processed = 0;
        var projections = new List<CandidateSearchProjection>();

        foreach (var profile in profiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            processed++;

            // Strict exclusion of contact PII: only profile identity, display name, status, timestamps
            var projection = CandidateSearchProjection.Create(
                candidateProfileId: profile.Id,
                userAccountId: profile.UserAccountId,
                displayName: profile.DisplayName,
                profileStatus: profile.ProfileStatus,
                visibilityStatus: profile.VisibilityStatus,
                discoverabilityStatus: profile.DiscoverabilityStatus,
                createdAt: profile.CreatedAt,
                lastActiveAt: profile.CreatedAt);

            projections.Add(projection);
        }

        if (projections.Count > 0)
        {
            await repository.AddRangeAsync(projections, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
        }

        var elapsed = DateTime.UtcNow - startTime;
        logger.LogInformation(
            "Candidate search projection rebuild completed in {ElapsedMs:F1}ms. Processed: {Processed}, Projected: {Projected}",
            elapsed.TotalMilliseconds, processed, projections.Count);

        return RebuildCandidateSearchProjectionsResult.Success(processed, projections.Count, watermark, elapsed);
    }
}
