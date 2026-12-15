using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E09;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E09;

public sealed class EfNotificationDeliveryRepository(AppDbContext context) : INotificationDeliveryRepository
{
    public async Task<NotificationPreference?> GetPreferenceAsync(
        Guid candidateProfileId,
        string purpose,
        string channel,
        CancellationToken cancellationToken = default)
    {
        var normalizedChannel = channel.Trim().ToLowerInvariant();
        var normalizedPurpose = purpose.Trim();

        return await context.NotificationPreferences
            .FirstOrDefaultAsync(
                x => x.CandidateProfileId == candidateProfileId &&
                     x.Purpose == normalizedPurpose &&
                     x.Channel == normalizedChannel,
                cancellationToken);
    }

    public async Task AddPreferenceAsync(
        NotificationPreference preference,
        CancellationToken cancellationToken = default)
    {
        await context.NotificationPreferences.AddAsync(preference, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdatePreferenceAsync(
        NotificationPreference preference,
        CancellationToken cancellationToken = default)
    {
        context.NotificationPreferences.Update(preference);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<NotificationDelivery?> GetDeliveryByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await context.NotificationDeliveries
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<NotificationDelivery?> GetDeliveryByProviderMessageIdAsync(
        string providerMessageId,
        CancellationToken cancellationToken = default)
    {
        return await context.NotificationDeliveries
            .FirstOrDefaultAsync(x => x.ProviderMessageId == providerMessageId, cancellationToken);
    }

    public async Task AddDeliveryAsync(
        NotificationDelivery delivery,
        CancellationToken cancellationToken = default)
    {
        await context.NotificationDeliveries.AddAsync(delivery, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateDeliveryAsync(
        NotificationDelivery delivery,
        CancellationToken cancellationToken = default)
    {
        context.NotificationDeliveries.Update(delivery);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByCandidateAsync(
        Guid candidateProfileId,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = context.NotificationDeliveries
            .Include(x => x.NotificationPreference)
            .Where(x => x.NotificationPreference != null &&
                        x.NotificationPreference.CandidateProfileId == candidateProfileId &&
                        x.Channel == "in-app");

        if (unreadOnly)
        {
            query = query.Where(x => x.Status != "OPENED" && x.Status != "CLICKED" && x.OpenedAt == null);
        }

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByOrganisationAsync(
        Guid organisationId,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        // For organisation context, deliveries with matching preferences or notifications
        // Candidate profile notifications are segregated from employer notifications
        var query = context.NotificationDeliveries
            .Include(x => x.NotificationPreference)
            .Where(x => x.NotificationPreference != null &&
                        x.NotificationPreference.CandidateProfileId == organisationId &&
                        x.Channel == "in-app");

        if (unreadOnly)
        {
            query = query.Where(x => x.Status != "OPENED" && x.Status != "CLICKED" && x.OpenedAt == null);
        }

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> MarkDeliveryReadAsync(
        Guid deliveryId,
        DateTime? readAt = null,
        CancellationToken cancellationToken = default)
    {
        var delivery = await context.NotificationDeliveries
            .FirstOrDefaultAsync(x => x.Id == deliveryId, cancellationToken);

        if (delivery == null)
        {
            return false;
        }

        delivery.MarkOpened(readAt ?? DateTime.UtcNow);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
