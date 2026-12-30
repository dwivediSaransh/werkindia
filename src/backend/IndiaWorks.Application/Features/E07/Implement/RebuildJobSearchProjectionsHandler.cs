using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E07;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E07.Implement;

public sealed class RebuildJobSearchProjectionsHandler(
    IJobSearchRebuildStore store,
    TimeProvider clock,
    ILogger<RebuildJobSearchProjectionsHandler> logger)
{
    public async Task<RebuildJobSearchProjectionsResult> HandleAsync(
        RebuildJobSearchProjectionsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.BatchSize is < 1 or > 1000 ||
            command.WatermarkSinceUtc is { Kind: not DateTimeKind.Utc } ||
            (command.TruncateBeforeRebuild && command.WatermarkSinceUtc.HasValue))
        {
            return RebuildJobSearchProjectionsResult.Failure("VALIDATION_FAILED",
                "Use a batch size from 1 to 1000 and provide a UTC watermark only for an incremental rebuild.");
        }

        var started = clock.GetTimestamp();
        var through = clock.GetUtcNow().UtcDateTime;
        if (command.WatermarkSinceUtc >= through)
            return RebuildJobSearchProjectionsResult.Success(0, 0, command.WatermarkSinceUtc.Value, TimeSpan.Zero);

        var rebuildId = Guid.NewGuid();
        logger.LogInformation("Starting job search rebuild {RebuildId}, full reset {Full}, cutoff {Watermark}",
            rebuildId, command.TruncateBeforeRebuild, through);

        var result = await store.InTransactionAsync(async () =>
        {
            if (command.TruncateBeforeRebuild)
                await store.ClearAsync(cancellationToken);

            int processed = 0;
            int rebuilt = 0;
            Guid? afterId = null;
            IReadOnlyList<JobSearchRebuildSource> page;
            do
            {
                page = await store.ReadPageAsync(command.WatermarkSinceUtc, through, afterId,
                    command.BatchSize, cancellationToken);
                if (page.Count == 0) break;

                var projections = new List<JobSearchProjection>(page.Count);
                foreach (var source in page)
                {
                    var job = source.Posting;
                    if (job.Status == DraftStatus.Published && (job.ExpiresAt is null || job.ExpiresAt > through))
                    {
                        projections.Add(JobSearchProjectorService.BuildProjection(job, source.OrganisationName,
                            source.OrganisationVerified, orgIndustryCode: source.IndustryCode,
                            employerSector: source.EmployerSector, employeeBand: source.EmployeeBand,
                            minSalary: source.MinimumSalary, maxSalary: source.MaximumSalary,
                            payFrequency: source.PayFrequency));
                    }
                }

                Guid[] replaceIds = command.TruncateBeforeRebuild ? [] : page.Select(source => source.Posting.Id).ToArray();
                await store.WritePageAsync(projections, replaceIds, cancellationToken);
                afterId = page[^1].Posting.Id;
                processed += page.Count;
                rebuilt += projections.Count;
                logger.LogInformation("Job search rebuild {RebuildId} processed {Processed} rows and prepared {Rebuilt} projections",
                    rebuildId, processed, rebuilt);
            }
            while (page.Count == command.BatchSize);

            return RebuildJobSearchProjectionsResult.Success(processed, rebuilt, through, TimeSpan.Zero);
        }, cancellationToken);

        var elapsed = clock.GetElapsedTime(started);
        logger.LogInformation("Job search rebuild {RebuildId} committed {Rebuilt} projections in {ElapsedMs} ms; watermark {Watermark}",
            rebuildId, result.TotalProjected, elapsed.TotalMilliseconds, result.WatermarkUtc);
        return result with { Elapsed = elapsed };
    }
}
