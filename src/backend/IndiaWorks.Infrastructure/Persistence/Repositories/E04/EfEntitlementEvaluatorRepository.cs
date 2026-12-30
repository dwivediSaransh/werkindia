using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Domain.E04;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E04;

public sealed class EfEntitlementEvaluatorRepository(AppDbContext dbContext) : IEntitlementEvaluatorRepository, IEntitlementBalanceRepository
{
    public async Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        return await dbContext.OrganisationSubscriptions
            .Where(s => s.OrganisationId == organisationId)
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trialing)
            .Where(s => s.CurrentPeriodStart <= DateTime.UtcNow && s.CurrentPeriodEnd > DateTime.UtcNow)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PlanEntitlement?> GetPlanEntitlementAsync(Guid planVersionId, string entitlementDefinitionCode, CancellationToken cancellationToken = default)
    {
        return await dbContext.PlanEntitlements
            .FirstOrDefaultAsync(
                pe => pe.PlanVersionId == planVersionId && pe.EntitlementDefinitionCode == entitlementDefinitionCode,
                cancellationToken);
    }

    public async Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(string code, CancellationToken cancellationToken = default)
    {
        return await dbContext.EntitlementDefinitions
            .FirstOrDefaultAsync(ed => ed.Code == code, cancellationToken);
    }

    public async Task<IReadOnlyList<EntitlementAllowance>> GetAllowancesAsync(
        Guid planVersionId, CancellationToken ct)
    {
        return await (
            from entitlement in dbContext.PlanEntitlements
            join definition in dbContext.EntitlementDefinitions
                on entitlement.EntitlementDefinitionCode equals definition.Code
            join version in dbContext.SubscriptionPlanVersions on entitlement.PlanVersionId equals version.Id
            where version.Id == planVersionId && version.Amount > 0 && entitlement.Enabled && definition.IsActive
            select new EntitlementAllowance(
                definition.Code, definition.Unit, definition.ResetCadence, entitlement.Limit))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<string, decimal>> GetUsageForWindowAsync(
        Guid organisationId, string[] entitlementCodes, DateTime start, DateTime end, CancellationToken ct)
    {
        return await dbContext.EntitlementUsageEvents
            .Where(usage => usage.OrganisationId == organisationId
                && entitlementCodes.Contains(usage.EntitlementDefinitionCode)
                && usage.EventDate >= start && usage.EventDate < end)
            .GroupBy(usage => usage.EntitlementDefinitionCode)
            .Select(group => new { Code = group.Key, Used = group.Sum(usage => usage.Quantity) })
            .ToDictionaryAsync(group => group.Code, group => group.Used, ct);
    }

    public async Task<decimal> GetUsageAsync(Guid organisationId, string entitlementDefinitionCode, DateTime windowStart, DateTime windowEnd, CancellationToken cancellationToken = default)
    {
        return await dbContext.EntitlementUsageEvents
            .Where(e => e.OrganisationId == organisationId)
            .Where(e => e.EntitlementDefinitionCode == entitlementDefinitionCode)
            .Where(e => e.EventDate >= windowStart && e.EventDate < windowEnd)
            .Select(e => e.Quantity)
            .SumAsync(cancellationToken);
    }
}