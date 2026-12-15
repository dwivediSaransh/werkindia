using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E07.Implement;

/// <summary>
/// Handles full or incremental truncation and rebuild of job search projections
/// with structured progress logging and watermark tracking.
/// </summary>
public sealed class RebuildJobSearchProjectionsHandler(
    IJobPostingRepository jobPostingRepository,
    IJobSearchProjectionRepository projectionRepository,
    JobSearchProjectorService projectorService,
    ILogger<RebuildJobSearchProjectionsHandler> logger)
{
    public async Task<RebuildJobSearchProjectionsResult> HandleAsync(
        RebuildJobSearchProjectionsCommand command,
        Func<Guid, string>? orgNameResolver = null,
        CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        var watermark = command.WatermarkSinceUtc ?? DateTime.MinValue;

        logger.LogInformation(
            "Starting job search projection rebuild. Watermark: {Watermark}, Truncate: {Truncate}",
            watermark, command.TruncateBeforeRebuild);

        if (command.TruncateBeforeRebuild)
        {
            await projectionRepository.TruncateAllAsync(cancellationToken);
            logger.LogInformation("Truncated existing search projection table.");
        }

        var postings = await jobPostingRepository.GetPublishedPostingsAsync(
            command.WatermarkSinceUtc,
            command.BatchSize > 0 ? command.BatchSize : 250,
            cancellationToken);

        int processed = 0;
        int projected = 0;

        foreach (var posting in postings)
        {
            cancellationToken.ThrowIfCancellationRequested();
            processed++;

            var orgName = orgNameResolver != null
                ? orgNameResolver(posting.OrganisationId)
                : $"Org-{posting.OrganisationId}";

            var res = await projectorService.ProjectJobAsync(
                posting,
                organisationName: orgName,
                isOrgVerified: true,
                directEmployer: true,
                cancellationToken: cancellationToken);

            if (res.IsSuccess && res.Projection != null)
            {
                projected++;
            }

            if (processed % 50 == 0)
            {
                logger.LogInformation(
                    "Rebuild progress: processed {Processed}/{Total} postings...",
                    processed, postings.Count);
            }
        }

        var elapsed = DateTime.UtcNow - startTime;
        logger.LogInformation(
            "Job search projection rebuild completed in {ElapsedMs:F1}ms. Processed: {Processed}, Projected: {Projected}",
            elapsed.TotalMilliseconds, processed, projected);

        return RebuildJobSearchProjectionsResult.Success(processed, projected, watermark, elapsed);
    }
}
