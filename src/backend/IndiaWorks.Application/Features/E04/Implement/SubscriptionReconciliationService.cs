namespace IndiaWorks.Application.Features.E04.Implement;

public sealed class SubscriptionReconciliationService(IOrganisationSubscriptionRepository subscriptions, TimeProvider clock)
{
    private const int GracePeriodDays = 3;

    public Task<int> ReconcileAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return subscriptions.ReconcileDueAsync(now, now.AddDays(-GracePeriodDays), cancellationToken);
    }
}
