using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E07.Implement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Workers.Workers;

/// <summary>
/// Background worker and CLI invoker for truncating and rebuilding job search projections.
/// Supports watermarked incremental updates and progress logging.
/// </summary>
public sealed class JobSearchProjectionRebuildWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<JobSearchProjectionRebuildWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("JobSearchProjectionRebuildWorker background execution started.");

        try
        {
            var command = new RebuildJobSearchProjectionsCommand(
                WatermarkSinceUtc: null,
                TruncateBeforeRebuild: false,
                BatchSize: 250);

            var result = await ExecuteRebuildAsync(command, stoppingToken);

            logger.LogInformation(
                "JobSearchProjectionRebuildWorker completed projection rebuild: Processed={Processed}, Projected={Projected}, Elapsed={Elapsed}",
                result.TotalProcessed,
                result.TotalProjected,
                result.Elapsed);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("JobSearchProjectionRebuildWorker stopped due to cancellation.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "JobSearchProjectionRebuildWorker encountered an unhandled exception.");
        }
    }

    public async Task<RebuildJobSearchProjectionsResult> ExecuteRebuildAsync(
        RebuildJobSearchProjectionsCommand command,
        CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<RebuildJobSearchProjectionsHandler>();
        return await handler.HandleAsync(command, cancellationToken: cancellationToken);
    }
}
