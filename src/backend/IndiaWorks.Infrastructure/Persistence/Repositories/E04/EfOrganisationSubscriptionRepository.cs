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

        public async Task<IReadOnlyList<OrganisationSubscription>> GetByStatusAsync(IEnumerable<SubscriptionStatus> statuses, CancellationToken cancellationToken = default)
        {
            return await dbContext.OrganisationSubscriptions
                .AsNoTracking()
                .Where(s => statuses.Contains(s.Status))
                .ToListAsync(cancellationToken);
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