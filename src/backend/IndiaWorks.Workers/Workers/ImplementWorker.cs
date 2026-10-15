using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E11.Implement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Workers.Workers;

/// <summary>
/// Background worker and CLI invoker for truncating and rebuilding candidate search projections.
/// Supports watermarked incremental updates and progress logging.
/// </summary>
public sealed class ImplementWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ImplementWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ImplementWorker background execution started.");

        try
        {
            var command = new RebuildCandidateSearchProjectionsCommand(
                WatermarkSinceUtc: null,
                TruncateBeforeRebuild: true,
                BatchSize: 250);

            var result = await ExecuteRebuildAsync(command, stoppingToken);

            logger.LogInformation(
                "ImplementWorker completed projection rebuild: Processed={Processed}, Projected={Projected}, Elapsed={Elapsed}",
                result.TotalProcessed,
                result.TotalProjected,
                result.Elapsed);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("ImplementWorker stopped due to cancellation.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "ImplementWorker encountered an unhandled exception.");
        }
    }

    public async Task<RebuildCandidateSearchProjectionsResult> ExecuteRebuildAsync(
        RebuildCandidateSearchProjectionsCommand command,
        CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<RebuildCandidateSearchProjectionsHandler>();
        return await handler.HandleAsync(command, cancellationToken: cancellationToken);
    }
}