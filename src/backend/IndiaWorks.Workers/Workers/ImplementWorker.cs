using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E04;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace IndiaWorks.Workers.Workers;

/// <summary>
/// Background worker that reconciles subscription states for renewal, past-due, and cancellation.
/// </summary>
public sealed class ImplementWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ImplementWorker> logger,
    IOperationalMetrics? metrics = null) : BackgroundService
{
    private const int GracePeriodDays = 3;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ImplementWorker background execution started.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await ProcessSubscriptionsAsync(stoppingToken);
                // Wait for an hour before next run, but allow early exit on cancellation.
                try
                {
                    await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // Exit loop if cancellation is requested during delay.
                    break;
                }
            }

            logger.LogInformation("ImplementWorker stopped gracefully.");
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

    private async Task ProcessSubscriptionsAsync(CancellationToken cancellationToken)
    {
        logger.LogDebug("ImplementWorker starting subscription reconciliation.");

        try
        {
            using var scope = scopeFactory.CreateScope();
            var subscriptionRepo = scope.ServiceProvider.GetRequiredService<IOrganisationSubscriptionRepository>();
            var planRepo = scope.ServiceProvider.GetRequiredService<ISubscriptionPlanRepository>();

            try
            {
                // 1. Handle renewals: subscriptions where period has ended and status is Active.
                var activeSubscriptions = await subscriptionRepo.GetByStatusAsync(
                    new[] { SubscriptionStatus.Active, SubscriptionStatus.Trialing }, cancellationToken);

                foreach (var sub in activeSubscriptions)
                {
                    if (sub.CurrentPeriodEnd < DateTime.UtcNow)
                    {
                        await ProcessRenewalAsync(sub, planRepo, subscriptionRepo, cancellationToken);
                    }
                }

                // 2. Handle past-due grace: subscriptions in PastDue status older than grace period.
                var pastDueSubscriptions = await subscriptionRepo.GetByStatusAsync(
                    new[] { SubscriptionStatus.PastDue }, cancellationToken);

                foreach (var sub in pastDueSubscriptions)
                {
                    if (sub.UpdatedAt.HasValue &&
                        DateTime.UtcNow - sub.UpdatedAt.Value > TimeSpan.FromDays(GracePeriodDays))
                    {
                        await ProcessPastDueGraceAsync(sub, subscriptionRepo, cancellationToken);
                    }
                }

                // 3. Handle cancellation at period end: subscriptions with CancelAtPeriodEnd true and period ended.
                var cancelAtEndSubscriptions = await subscriptionRepo.GetByStatusAsync(
                    new[] { SubscriptionStatus.CancelAtPeriodEnd }, cancellationToken);

                foreach (var sub in cancelAtEndSubscriptions)
                {
                    if (sub.CurrentPeriodEnd < DateTime.UtcNow)
                    {
                        await ProcessCancellationAtPeriodEndAsync(sub, subscriptionRepo, cancellationToken);
                    }
                }
            }
            catch (Exception ex)
            {
                metrics?.RecordWebhookRetry();
                logger.LogError(ex, "Error during subscription reconciliation.");
                // Continue processing other subscriptions? We'll just log and continue.
            }
        }
        catch (Exception ex)
        {
            metrics?.RecordWebhookRetry();
            logger.LogError(ex, "Error during subscription reconciliation.");
        }

        logger.LogDebug("ImplementWorker completed subscription reconciliation.");
    }

    private async Task ProcessRenewalAsync(
        OrganisationSubscription subscription,
        ISubscriptionPlanRepository planRepo,
        IOrganisationSubscriptionRepository subscriptionRepo,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Processing renewal for subscription {SubscriptionId}: period ended at {PeriodEnd}",
            subscription.Id, subscription.CurrentPeriodEnd);

        // Only verified provider fulfillment may extend a paid period. A timer cannot prove payment.
        subscription.UpdateStatus(SubscriptionStatus.Expired);
        await subscriptionRepo.UpdateAsync(subscription, cancellationToken);
        await subscriptionRepo.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Subscription period expired; verified payment is required for renewal.");
    }

    private async Task ProcessPastDueGraceAsync(
        OrganisationSubscription subscription,
        IOrganisationSubscriptionRepository subscriptionRepo,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Moving past-due subscription {SubscriptionId} to Suspended after grace period.",
            subscription.Id);

        subscription.UpdateStatus(SubscriptionStatus.Suspended);
        await subscriptionRepo.UpdateAsync(subscription, cancellationToken);
        await subscriptionRepo.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Subscription {SubscriptionId} status changed to Suspended.",
            subscription.Id);
    }

    private async Task ProcessCancellationAtPeriodEndAsync(
        OrganisationSubscription subscription,
        IOrganisationSubscriptionRepository subscriptionRepo,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Processing cancellation at period end for subscription {SubscriptionId}: period ended at {PeriodEnd}",
            subscription.Id, subscription.CurrentPeriodEnd);

        subscription.UpdateStatus(SubscriptionStatus.Cancelled);
        subscription.SetCancelAtPeriodEnd(false); // Clear the flag.
        await subscriptionRepo.UpdateAsync(subscription, cancellationToken);
        await subscriptionRepo.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Subscription {SubscriptionId} status changed to Cancelled.",
            subscription.Id);
    }
}