using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Application.Features.E04.Implement;

public sealed record EntitlementAllowance(
    string Code, EntitlementUnit Unit, ResetCadence Cadence, decimal? Limit);

public sealed record EntitlementBalance(EntitlementAllowance Allowance, decimal Used)
{
    public decimal? Remaining => Allowance.Limit is { } limit ? Math.Max(0, limit - Used) : null;
}

public interface IEntitlementBalanceRepository
{
    Task<IReadOnlyList<EntitlementAllowance>> GetAllowancesAsync(Guid planVersionId, CancellationToken ct);

    Task<IReadOnlyDictionary<string, decimal>> GetUsageForWindowAsync(
        Guid organisationId, string[] entitlementCodes, DateTime start, DateTime end, CancellationToken ct);
}

public sealed class EntitlementBalanceReader(
    IEntitlementEvaluatorRepository subscriptions,
    IEntitlementBalanceRepository balances,
    IJobPublicationStore publication)
{
    public async Task<IReadOnlyList<EntitlementBalance>> ReadAsync(Guid organisationId, CancellationToken ct)
    {
        var subscription = await subscriptions.GetActiveSubscriptionAsync(organisationId, ct);
        if (subscription is null)
            return [];

        var allowances = await balances.GetAllowancesAsync(subscription.PlanId, ct);
        var results = new List<EntitlementBalance>(allowances.Count);
        var now = DateTime.UtcNow;

        var jobSlots = allowances.FirstOrDefault(allowance => allowance.Code == "JOB_SLOTS");
        if (jobSlots is not null)
            results.Add(new EntitlementBalance(jobSlots, await publication.ActiveJobCountAsync(organisationId, ct)));

        var meteredAllowances = allowances.Where(allowance => allowance.Code != "JOB_SLOTS");
        foreach (var group in meteredAllowances.GroupBy(allowance => allowance.Cadence))
        {
            var (start, end) = EntitlementEvaluator.CalculateWindow(group.Key, subscription, now);
            var usage = await balances.GetUsageForWindowAsync(
                organisationId, group.Select(allowance => allowance.Code).ToArray(), start, end, ct);

            results.AddRange(group.Select(allowance =>
                new EntitlementBalance(allowance, usage.GetValueOrDefault(allowance.Code))));
        }

        return results.OrderBy(result => result.Allowance.Code, StringComparer.Ordinal).ToArray();
    }
}
