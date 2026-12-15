using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E09;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E09;

public sealed class EfJobAlertRepository(AppDbContext context) : IJobAlertRepository
{
    public async Task<SavedJobSearch?> GetSavedSearchByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.SavedJobSearches
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<SavedJobSearch?> GetSavedSearchByNameAsync(Guid candidateProfileId, string name, CancellationToken cancellationToken = default)
    {
        return await context.SavedJobSearches
            .FirstOrDefaultAsync(x => x.CandidateProfileId == candidateProfileId && x.Name == name, cancellationToken);
    }

    public async Task<IReadOnlyList<SavedJobSearch>> GetSavedSearchesByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await context.SavedJobSearches
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .OrderByDescending(x => x.UpdatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default)
    {
        await context.SavedJobSearches.AddAsync(search, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default)
    {
        context.SavedJobSearches.Update(search);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default)
    {
        context.SavedJobSearches.Remove(search);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task ClearDefaultSavedSearchesAsync(Guid candidateProfileId, Guid exceptId, CancellationToken cancellationToken = default)
    {
        var defaults = await context.SavedJobSearches
            .Where(x => x.CandidateProfileId == candidateProfileId && x.Id != exceptId && x.IsDefault)
            .ToListAsync(cancellationToken);

        foreach (var def in defaults)
        {
            def.SetDefault(false);
        }

        if (defaults.Count > 0)
            await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<JobAlertSubscription?> GetSubscriptionByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.JobAlertSubscriptions
            .Include(x => x.SavedJobSearch)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<JobAlertSubscription>> GetSubscriptionsByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await context.JobAlertSubscriptions
            .Include(x => x.SavedJobSearch)
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<JobAlertSubscription>> GetActiveSubscriptionsAsync(Guid? subscriptionId = null, CancellationToken cancellationToken = default)
    {
        var query = context.JobAlertSubscriptions
            .Include(x => x.SavedJobSearch)
            .Where(x => x.IsActive);

        if (subscriptionId.HasValue && subscriptionId.Value != Guid.Empty)
            query = query.Where(x => x.Id == subscriptionId.Value);

        return await query
            .OrderBy(x => x.Watermark)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default)
    {
        await context.JobAlertSubscriptions.AddAsync(subscription, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default)
    {
        context.JobAlertSubscriptions.Update(subscription);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default)
    {
        context.JobAlertSubscriptions.Remove(subscription);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRunAsync(JobAlertRun run, CancellationToken cancellationToken = default)
    {
        await context.JobAlertRuns.AddAsync(run, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateRunAsync(JobAlertRun run, CancellationToken cancellationToken = default)
    {
        context.JobAlertRuns.Update(run);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeliveryExistsAsync(Guid subscriptionId, Guid jobPostingId, string channel, string deliveryWindowKey, CancellationToken cancellationToken = default)
    {
        return await context.JobAlertDeliveries.AnyAsync(x =>
            x.JobAlertSubscriptionId == subscriptionId &&
            x.JobPostingId == jobPostingId &&
            x.Channel == channel &&
            x.DeliveryWindowKey == deliveryWindowKey, cancellationToken);
    }

    public async Task<(IReadOnlyList<JobAlertDelivery> Items, int TotalCount, string? NextCursor)> GetDeliveriesAsync(
        Guid candidateProfileId,
        Guid? subscriptionId,
        int first,
        string? after,
        CancellationToken cancellationToken = default)
    {
        var query = context.JobAlertDeliveries
            .Where(x => x.CandidateProfileId == candidateProfileId);

        if (subscriptionId.HasValue && subscriptionId.Value != Guid.Empty)
            query = query.Where(x => x.JobAlertSubscriptionId == subscriptionId.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        if (!string.IsNullOrEmpty(after))
        {
            var parts = Encoding.UTF8.GetString(Convert.FromBase64String(after)).Split('|');
            if (parts.Length == 2 && DateTime.TryParse(parts[0], out var afterQueuedAt) && Guid.TryParse(parts[1], out var afterId))
            {
                query = query.Where(x => x.QueuedAt < afterQueuedAt || (x.QueuedAt == afterQueuedAt && x.Id > afterId));
            }
        }

        var items = await query
            .OrderByDescending(x => x.QueuedAt)
            .ThenBy(x => x.Id)
            .Take(first + 1)
            .ToListAsync(cancellationToken);

        string? nextCursor = null;
        if (items.Count > first)
        {
            items.RemoveAt(first);
            var last = items[^1];
            nextCursor = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{last.QueuedAt:o}|{last.Id}"));
        }

        return (items, totalCount, nextCursor);
    }

    public async Task AddDeliveryAsync(JobAlertDelivery delivery, CancellationToken cancellationToken = default)
    {
        await context.JobAlertDeliveries.AddAsync(delivery, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}
