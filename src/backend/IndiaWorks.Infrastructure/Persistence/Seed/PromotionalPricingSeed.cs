using IndiaWorks.Domain.E04;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Seed;

/// <summary>Operator-invoked, idempotent promotion bootstrap. Runtime prices and quotas come from the database.</summary>
public static class PromotionalPricingSeed
{
    private static readonly Guid FreePromotionVersion = Guid.Parse("27bd5e03-4737-4d68-aa65-110023112300");
    private static readonly Guid PaidPromotionVersion = Guid.Parse("27bd5e03-4737-4d68-aa65-110023112399");
    public static async Task ApplyAsync(AppDbContext db, CancellationToken ct = default)
    {
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource='IndiaWorks:PromotionalPricing:20261123',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000; IF @r<0 THROW 51000,'Pricing bootstrap lock unavailable',1;", ct);
            // A completed promotion bootstrap never overrides later operator-authored catalogue versions.
            if (await db.SubscriptionPlanVersions.AnyAsync(v => v.Id == FreePromotionVersion, ct) && await db.SubscriptionPlanVersions.AnyAsync(v => v.Id == PaidPromotionVersion, ct))
            { await transaction.CommitAsync(ct); return; }
            var free = await VersionAsync(db, "FREE_EVALUATION", FreePromotionVersion, 0m, 30, 1m, ct);
            await VersionAsync(db, "STARTER", PaidPromotionVersion, 99m, null, 10m, ct);
            // Existing trial periods retain their original dates; this is not another free month.
            var legacyFreeIds = await db.SubscriptionPlanVersions.Where(v => v.PlanId == free.PlanId && v.Id != free.Id).Select(v => v.Id).ToListAsync(ct);
            var trials = await db.OrganisationSubscriptions.Where(s => legacyFreeIds.Contains(s.PlanId)).ToListAsync(ct);
            foreach (var trial in trials)
            {
                trial.ChangePlan(free.Id);
                var postings = await db.JobPostings.Where(j => j.OrganisationId == trial.OrganisationId && (j.Status == IndiaWorks.Domain.E05.DraftStatus.Published || j.Status == IndiaWorks.Domain.E05.DraftStatus.Paused)).ToListAsync(ct);
                foreach (var posting in postings) posting.LimitAvailabilityUntil(trial.CurrentPeriodEnd);
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        });
    }
    private static async Task<SubscriptionPlanVersion> VersionAsync(AppDbContext db, string code, Guid versionId, decimal amount, int? trialDays, decimal slots, CancellationToken ct)
    {
        var plan = await db.SubscriptionPlans.SingleAsync(p => p.Code == code && p.IsActive, ct);
        var latest = await db.SubscriptionPlanVersions.Where(v => v.PlanId == plan.Id && v.Interval == BillingInterval.Monthly).OrderByDescending(v => v.CreatedAt).FirstOrDefaultAsync(ct);
        var installed = await db.SubscriptionPlanVersions.SingleOrDefaultAsync(v => v.Id == versionId, ct);
        if (installed is not null) return installed;
        var version = SubscriptionPlanVersion.Create(plan.Id, BillingInterval.Monthly, "INR", amount, trialDays, versionId);
        db.SubscriptionPlanVersions.Add(version);
        var entitlements = latest is null ? [] : await db.PlanEntitlements.Where(e => e.PlanVersionId == latest.Id).ToListAsync(ct);
        foreach (var entitlement in entitlements.Where(e => e.EntitlementDefinitionCode != "JOB_SLOTS"))
        {
            var definition = await db.EntitlementDefinitions.SingleAsync(d => d.Code == entitlement.EntitlementDefinitionCode, ct);
            db.PlanEntitlements.Add(PlanEntitlement.Create(version, definition, entitlement.Enabled, entitlement.Limit));
        }
        var jobs = await db.EntitlementDefinitions.SingleAsync(d => d.Code == "JOB_SLOTS", ct);
        db.PlanEntitlements.Add(PlanEntitlement.Create(version, jobs, true, slots));
        await db.SaveChangesAsync(ct);
        return version;
    }
}
