using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Domain.E04;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E04;

/// <summary>
/// Entity Framework implementation of IOrganisationSubscriptionRepository.
/// </summary>
public sealed class EfOrganisationSubscriptionRepository(AppDbContext dbContext) : IOrganisationSubscriptionRepository
{
    public async Task<OrganisationSubscription?> GetByIdAsync(Guid subscriptionId, CancellationToken cancellationToken = default)
    {
        return await dbContext.OrganisationSubscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == subscriptionId, cancellationToken);
    }

    public async Task<OrganisationSubscription?> GetActiveSubscriptionByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        return await dbContext.OrganisationSubscriptions
            .AsNoTracking()
            .Where(s => s.OrganisationId == organisationId)
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trialing)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<int> ReconcileDueAsync(DateTime nowUtc, DateTime graceCutoffUtc, CancellationToken cancellationToken)
    {
        // Evaluate eligibility inside the update. Capture can extend the same row while the
        // worker runs, and an earlier snapshot must never overwrite that paid period.
        return dbContext.OrganisationSubscriptions
            .Where(s =>
                (s.CurrentPeriodEnd <= nowUtc &&
                    (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trialing ||
                     s.Status == SubscriptionStatus.CancelAtPeriodEnd ||
                     (s.CancelAtPeriodEnd && (s.Status == SubscriptionStatus.PastDue || s.Status == SubscriptionStatus.Suspended)))) ||
                (s.Status == SubscriptionStatus.PastDue && (s.UpdatedAt ?? s.CurrentPeriodEnd) <= graceCutoffUtc))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(s => s.Status, s =>
                    s.CurrentPeriodEnd <= nowUtc && (s.CancelAtPeriodEnd || s.Status == SubscriptionStatus.CancelAtPeriodEnd)
                        ? SubscriptionStatus.Cancelled
                        : s.Status == SubscriptionStatus.PastDue ? SubscriptionStatus.Suspended : SubscriptionStatus.Expired)
                .SetProperty(s => s.CancelAtPeriodEnd, s => s.CurrentPeriodEnd > nowUtc && s.CancelAtPeriodEnd)
                .SetProperty(s => s.UpdatedAt, nowUtc), cancellationToken);
    }

    public async Task AddAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default)
    {
        await dbContext.OrganisationSubscriptions.AddAsync(subscription, cancellationToken);
    }

    public async Task UpdateAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default)
    {
        dbContext.OrganisationSubscriptions.Update(subscription);
        await Task.CompletedTask;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}