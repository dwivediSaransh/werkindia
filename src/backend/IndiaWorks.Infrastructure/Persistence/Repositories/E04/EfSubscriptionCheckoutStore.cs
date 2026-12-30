using IndiaWorks.Domain.E04;
using IndiaWorks.Application.Features.E04.Create;
using Microsoft.EntityFrameworkCore;
namespace IndiaWorks.Infrastructure.Persistence.Repositories.E04;
public sealed class EfSubscriptionCheckoutStore(AppDbContext db) : ISubscriptionCheckoutStore
{
    private async Task<T> Locked<T>(Guid organisation, Func<Task<T>> work, CancellationToken ct)
    {
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var resource = "job-publication:" + organisation.ToString("N");
            await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={resource},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000; IF @r<0 THROW 51000,'Billing lock unavailable',1;", ct);
            var result = await work(); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return result;
        });
    }
    public Task<CheckoutClaim> ClaimAsync(Guid organisation, SubscriptionPlanVersion version, CancellationToken ct) => Locked(organisation, async () =>
    {
        var now = DateTime.UtcNow;
        var paidActive = await (from s in db.OrganisationSubscriptions join v in db.SubscriptionPlanVersions on s.PlanId equals v.Id where s.OrganisationId == organisation && s.Status == SubscriptionStatus.Active && s.CurrentPeriodEnd > now && v.Amount > 0 select s.Id).AnyAsync(ct);
        if (paidActive) return new CheckoutClaim(null, false, "PAID_PLAN_ALREADY_ACTIVE");
        var existing = await db.Set<PaymentCheckout>().Where(c => c.OrganisationId == organisation && (c.Status == "Creating" || c.Status == "Unknown" || c.Status == "Open")).OrderByDescending(c => c.CreatedAt).FirstOrDefaultAsync(ct);
        if (existing is not null) return new CheckoutClaim(existing, false);
        var checkout = PaymentCheckout.Create(organisation, version.Id, version.Amount!.Value, version.Currency, now);
        db.Add(checkout); return new CheckoutClaim(checkout, true);
    }, ct);
    public Task<PaymentCheckout?> GetAsync(Guid id, CancellationToken ct) => db.Set<PaymentCheckout>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
    public async Task SaveCreationAsync(Guid id, PaymentLinkCreation result, CancellationToken ct)
    {
        var checkout = await db.Set<PaymentCheckout>().SingleAsync(x => x.Id == id, ct);
        if (result.Success) checkout.Open(result.LinkId!, result.Url!);
        else checkout.CreationFailed(result.ErrorCode ?? "CHECKOUT_FAILED", result.Ambiguous);
        await db.SaveChangesAsync(ct);
    }
    public async Task<bool> CloseUnpaidAsync(Guid id, CancellationToken ct, bool cancelled = false)
    {
        var header = await GetAsync(id, ct);
        if (header is null) return false;
        return await Locked(header.OrganisationId, async () =>
        {
            var checkout = await db.PaymentCheckouts.SingleAsync(x => x.Id == id, ct);
            if (checkout.Status == "Open") checkout.CloseUnpaid(cancelled);
            return checkout.Status is "Cancelled" or "Expired";
        }, ct);
    }
    public async Task<bool> ActivateAsync(Guid id, string paymentId, DateTime paidAt, CancellationToken ct)
    {
        var header = await GetAsync(id, ct); if (header is null) return false;
        return await Locked(header.OrganisationId, async () =>
        {
            var checkout = await db.Set<PaymentCheckout>().SingleAsync(x => x.Id == id, ct);
            if (checkout.Status == "Paid") return checkout.ProviderPaymentId == paymentId;
            if (checkout.Status != "Open" || string.IsNullOrWhiteSpace(paymentId)) return false;
            if (await db.Set<PaymentCheckout>().AnyAsync(x => x.Id != id && x.ProviderPaymentId == paymentId, ct)) return false;
            if (paidAt < checkout.CreatedAt.AddMinutes(-5) || paidAt > DateTime.UtcNow.AddMinutes(5) || paidAt > checkout.ExpiresAt.AddMinutes(5) || !checkout.MarkPaid(paymentId, paidAt)) return false;
            var subscription = await db.OrganisationSubscriptions.SingleOrDefaultAsync(x => x.OrganisationId == checkout.OrganisationId, ct);
            if (subscription is not null && paidAt.AddMonths(1) > DateTime.UtcNow)
            {
                var previousPlanCode = await (from version in db.SubscriptionPlanVersions join plan in db.SubscriptionPlans on version.PlanId equals plan.Id where version.Id == subscription.PlanId select plan.Code).SingleOrDefaultAsync(ct);
                if (previousPlanCode == "FREE_EVALUATION")
                {
                    var freePostings = await db.JobPostings.Where(j => j.OrganisationId == checkout.OrganisationId && j.ExpiresAt == subscription.CurrentPeriodEnd && (j.Status == IndiaWorks.Domain.E05.DraftStatus.Published || j.Status == IndiaWorks.Domain.E05.DraftStatus.Paused)).ToListAsync(ct);
                    foreach (var posting in freePostings) posting.ExtendAvailabilityAfterPayment(paidAt.AddMonths(1));
                }
            }
            if (subscription is null) { subscription = OrganisationSubscription.Create(checkout.OrganisationId, checkout.PlanVersionId, paidAt, paidAt.AddMonths(1)); db.Add(subscription); }
            else { subscription.ChangePlan(checkout.PlanVersionId); subscription.UpdatePeriod(paidAt, paidAt.AddMonths(1)); }
            subscription.UpdateStatus(paidAt.AddMonths(1) > DateTime.UtcNow ? SubscriptionStatus.Active : SubscriptionStatus.Expired); subscription.SetCancelAtPeriodEnd(false);
            db.PaymentTransactions.Add(PaymentTransaction.Create(checkout.OrganisationId, null, "Razorpay", paymentId, "Payment", "Succeeded", checkout.Currency, checkout.Amount, null, null, paidAt));
            return true;
        }, ct);
    }
}
