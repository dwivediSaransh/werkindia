using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E09.Implement;

public sealed record JobAlertEvaluationCommand(
    DateTime? EvaluationTimeUtc = null,
    Guid? SubscriptionId = null,
    int BatchLimit = 100);

public sealed record JobAlertEvaluationResult(
    int SubscriptionsEvaluated,
    int TotalMatchesFound,
    int TotalDeliveriesQueued,
    int SkippedQuietHours,
    int SkippedBlockedEmployers,
    int SkippedAlreadyDelivered,
    TimeSpan Elapsed);

public sealed class JobAlertEvaluationService(
    IJobAlertRepository alertRepository,
    IJobPostingRepository jobPostingRepository,
    ICandidateBlockedEmployerProvider blockedEmployerProvider,
    ILogger<JobAlertEvaluationService> logger)
{
    public async Task<JobAlertEvaluationResult> EvaluateAlertsAsync(
        JobAlertEvaluationCommand command,
        CancellationToken cancellationToken = default)
    {
        var startTimestamp = DateTime.UtcNow;
        var now = command.EvaluationTimeUtc ?? DateTime.UtcNow;

        var subscriptions = await alertRepository.GetActiveSubscriptionsAsync(command.SubscriptionId, cancellationToken);
        logger.LogInformation("Found {Count} active job alert subscriptions to evaluate.", subscriptions.Count);

        int evaluated = 0;
        int matches = 0;
        int queued = 0;
        int skippedQuiet = 0;
        int skippedBlocked = 0;
        int skippedDedupe = 0;

        foreach (var sub in subscriptions)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            // 1. Quiet hours policy check
            if (sub.IsInQuietHours(now))
            {
                logger.LogInformation("Subscription {SubId} skipped due to active quiet hours.", sub.Id);
                skippedQuiet++;
                continue;
            }

            evaluated++;
            var watermarkFrom = sub.Watermark;
            var newWatermark = now;

            // 2. Query newly published jobs since watermark
            var candidateJobs = await jobPostingRepository.GetPublishedPostingsAsync(
                watermarkFrom,
                command.BatchLimit,
                cancellationToken);

            var matchingJobs = new List<JobPosting>();
            foreach (var job in candidateJobs)
            {
                // Ensure published
                if (job.Status != DraftStatus.Published)
                    continue;

                // 3. Blocked employer policy check
                if (await blockedEmployerProvider.IsEmployerBlockedAsync(sub.CandidateProfileId, job.OrganisationId, cancellationToken))
                {
                    logger.LogInformation("Job {JobId} from employer {OrgId} excluded for candidate {CandidateId} (employer blocked).",
                        job.Id, job.OrganisationId, sub.CandidateProfileId);
                    skippedBlocked++;
                    continue;
                }

                // Match filter criteria
                if (MatchesFilter(job, sub.FilterJson))
                {
                    matchingJobs.Add(job);
                }
            }

            matches += matchingJobs.Count;

            // 4. Start alert run
            var run = JobAlertRun.Start(sub.Id, watermarkFrom, newWatermark, now);
            await alertRepository.AddRunAsync(run, cancellationToken);

            int runDeliveries = 0;
            string dateWindow = $"{now:yyyyMMdd}";

            foreach (var job in matchingJobs)
            {
                var dedupeKey = JobAlertDelivery.BuildDedupeKey(job.Id, sub.Channel, dateWindow);

                // 5. Per-job delivery dedupe check
                var alreadyDelivered = await alertRepository.DeliveryExistsAsync(
                    sub.Id, job.Id, sub.Channel, dedupeKey, cancellationToken);

                if (alreadyDelivered)
                {
                    logger.LogInformation("Job {JobId} already delivered for subscription {SubId} on channel {Channel} (dedupe).",
                        job.Id, sub.Id, sub.Channel);
                    skippedDedupe++;
                    continue;
                }

                // 6. Queue delivery
                var delivery = JobAlertDelivery.Create(
                    run.Id,
                    sub.Id,
                    sub.CandidateProfileId,
                    job.Id,
                    sub.Channel,
                    dedupeKey,
                    now);

                await alertRepository.AddDeliveryAsync(delivery, cancellationToken);
                runDeliveries++;
                queued++;
            }

            // 7. Complete run and advance watermark
            run.Complete(matchingJobs.Count, now);
            await alertRepository.UpdateRunAsync(run, cancellationToken);

            sub.AdvanceWatermark(newWatermark);
            await alertRepository.UpdateSubscriptionAsync(sub, cancellationToken);
        }

        var elapsed = DateTime.UtcNow - startTimestamp;
        return new JobAlertEvaluationResult(
            SubscriptionsEvaluated: evaluated,
            TotalMatchesFound: matches,
            TotalDeliveriesQueued: queued,
            SkippedQuietHours: skippedQuiet,
            SkippedBlockedEmployers: skippedBlocked,
            SkippedAlreadyDelivered: skippedDedupe,
            Elapsed: elapsed);
    }

    private static bool MatchesFilter(JobPosting job, string filterJson)
    {
        if (string.IsNullOrWhiteSpace(filterJson) || filterJson == "{}")
            return true;

        try
        {
            using var doc = JsonDocument.Parse(filterJson);
            var root = doc.RootElement;

            if (root.TryGetProperty("keywords", out var kwProp))
            {
                var kw = kwProp.GetString();
                if (!string.IsNullOrWhiteSpace(kw))
                {
                    var title = job.Title ?? string.Empty;
                    var description = job.Description ?? string.Empty;
                    if (!title.Contains(kw, StringComparison.OrdinalIgnoreCase) &&
                        !description.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }
            }

            if (root.TryGetProperty("cities", out var citiesProp) && citiesProp.ValueKind == JsonValueKind.Array)
            {
                var cities = citiesProp.EnumerateArray()
                    .Select(c => c.GetString())
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Select(c => c!)
                    .ToList();

                if (cities.Count > 0)
                {
                    var locAddresses = job.JobLocations?
                        .Select(l => $"{l.AddressLine1} {l.AddressLine2}")
                        .Where(a => !string.IsNullOrWhiteSpace(a)) ?? Enumerable.Empty<string>();

                    if (!locAddresses.Any(addr => cities.Any(c => addr.Contains(c, StringComparison.OrdinalIgnoreCase))))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
        catch
        {
            return true;
        }
    }
}
