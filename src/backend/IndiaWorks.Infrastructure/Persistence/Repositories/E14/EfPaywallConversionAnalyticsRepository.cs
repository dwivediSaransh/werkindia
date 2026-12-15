using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E04;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E14;

public sealed class EfPaywallConversionAnalyticsRepository : IPaywallConversionAnalyticsRepository
{
    private readonly AppDbContext _context;

    public EfPaywallConversionAnalyticsRepository(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<IReadOnlyList<CandidatePaywallEvent>> GetPaywallEventsAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        Guid? organisationId,
        CancellationToken ct = default)
    {
        IQueryable<CandidatePaywallEvent> query = _context.CandidatePaywallEvents.AsNoTracking();

        if (fromUtc.HasValue)
        {
            query = query.Where(e => e.CreatedAt >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(e => e.CreatedAt <= toUtc.Value);
        }

        if (organisationId.HasValue && organisationId.Value != Guid.Empty)
        {
            query = query.Where(e => e.OrganisationId == organisationId.Value);
        }

        return await query.OrderBy(e => e.CreatedAt).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<OrganisationSubscription>> GetSubscriptionsAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        Guid? organisationId,
        CancellationToken ct = default)
    {
        IQueryable<OrganisationSubscription> query = _context.OrganisationSubscriptions.AsNoTracking();

        if (fromUtc.HasValue)
        {
            query = query.Where(s => s.CreatedAt >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(s => s.CreatedAt <= toUtc.Value);
        }

        if (organisationId.HasValue && organisationId.Value != Guid.Empty)
        {
            query = query.Where(s => s.OrganisationId == organisationId.Value);
        }

        return await query.OrderBy(s => s.CreatedAt).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<BillingWebhookInbox>> GetCheckoutEventsAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken ct = default)
    {
        IQueryable<BillingWebhookInbox> query = _context.BillingWebhookInbox.AsNoTracking();

        if (fromUtc.HasValue)
        {
            query = query.Where(b => b.ReceivedAt >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(b => b.ReceivedAt <= toUtc.Value);
        }

        return await query.OrderBy(b => b.ReceivedAt).ToListAsync(ct);
    }
}
