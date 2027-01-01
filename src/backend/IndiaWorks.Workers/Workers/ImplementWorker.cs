using System.Diagnostics;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E14.Implement;

namespace IndiaWorks.Workers.Workers;

/// <summary>Reconciles subscriptions on startup and while the worker host is running.</summary>
public sealed class ImplementWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ImplementWorker> logger,
    TimeProvider clock,
    IOperationalMetrics? metrics = null) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ReconcileOnceAsync(stoppingToken);
            await Task.Delay(Interval, clock, stoppingToken);
        }
    }

    public async Task ReconcileOnceAsync(CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var reconciliation = scope.ServiceProvider.GetRequiredService<SubscriptionReconciliationService>();
            var changed = await reconciliation.ReconcileAsync(cancellationToken);
            logger.LogInformation("Subscription reconciliation committed {ChangedCount} transitions in {ElapsedMs} ms.",
                changed, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            metrics?.RecordWebhookRetry();
            logger.LogError("Subscription reconciliation failed with {Code} ({ErrorType}) after {ElapsedMs} ms.",
                "SUBSCRIPTION_RECONCILIATION_FAILED", error.GetType().Name, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }
}
