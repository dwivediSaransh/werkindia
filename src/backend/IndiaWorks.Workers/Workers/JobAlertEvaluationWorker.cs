using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E09.Implement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Workers.Workers;

/// <summary>
/// Background worker evaluating new eligible jobs against candidate job alert subscriptions.
/// Evaluates watermark windows, excludes blocked employers and prior deliveries (dedupe),
/// respects quiet hours, and queues notification delivery records.
/// </summary>
public sealed class JobAlertEvaluationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<JobAlertEvaluationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("JobAlertEvaluationWorker background execution started.");

        try
        {
            var command = new JobAlertEvaluationCommand();
            var result = await ExecuteEvaluationAsync(command, stoppingToken);

            logger.LogInformation(
                "JobAlertEvaluationWorker completed evaluation: Evaluated={Evaluated}, Matches={Matches}, Queued={Queued}, SkippedQuiet={SkippedQuiet}, SkippedBlocked={SkippedBlocked}, SkippedDedupe={SkippedDedupe}, Elapsed={Elapsed}",
                result.SubscriptionsEvaluated,
                result.TotalMatchesFound,
                result.TotalDeliveriesQueued,
                result.SkippedQuietHours,
                result.SkippedBlockedEmployers,
                result.SkippedAlreadyDelivered,
                result.Elapsed);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("JobAlertEvaluationWorker stopped due to cancellation.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "JobAlertEvaluationWorker encountered an unhandled exception.");
        }
    }

    public async Task<JobAlertEvaluationResult> ExecuteEvaluationAsync(
        JobAlertEvaluationCommand command,
        CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<JobAlertEvaluationService>();
        return await service.EvaluateAlertsAsync(command, cancellationToken);
    }
}
