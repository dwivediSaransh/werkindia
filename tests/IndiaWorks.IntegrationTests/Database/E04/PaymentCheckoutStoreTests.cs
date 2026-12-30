using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E04;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.IntegrationTests.Database.E04;
public sealed class PaymentCheckoutStoreTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    private AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(database.ConnectionString).Options);

    [Fact]
    public async Task ConcurrentCheckoutAndCaptureAreDurableIdempotentAndPreserveTheQuotedPrice()
    {
        database.ResetDatabase();

        Guid organisationId; Guid versionId;
        await using (var db = Context())
        {
            await db.Database.MigrateAsync();
            var organisation = Organisation.Create("Synthetic checkout employer");
            var plan = SubscriptionPlan.Create("STARTER", "Starter");
            var version = plan.AddVersion(BillingInterval.Monthly, "INR", 99m);
            db.Add(organisation); db.Add(plan); await db.SaveChangesAsync(); organisationId = organisation.Id; versionId = version.Id;
        }
        async Task<CheckoutClaim> Claim()
        {
            await using var db = Context(); var version = await db.SubscriptionPlanVersions.SingleAsync(v => v.Id == versionId);
            return await new EfSubscriptionCheckoutStore(db).ClaimAsync(organisationId, version, default);
        }
        var claims = await Task.WhenAll(Claim(), Claim());
        Assert.Single(claims, c => c.Created); Assert.Equal(claims[0].Checkout!.Id, claims[1].Checkout!.Id);
        var checkoutId = claims[0].Checkout!.Id;
        await using (var db = Context())
        {
            await new EfSubscriptionCheckoutStore(db).SaveCreationAsync(checkoutId, new(true, "plink_synthetic", "https://rzp.io/rzp/synthetic"), default);
            var version = await db.SubscriptionPlanVersions.SingleAsync(v => v.Id == versionId);
            db.Add(SubscriptionPlanVersion.Create(version.PlanId, BillingInterval.Monthly, "INR", 199m)); await db.SaveChangesAsync();
            Assert.Equal(99m, (await db.PaymentCheckouts.SingleAsync()).Amount);
        }
        var paidAt = DateTime.UtcNow;
        async Task<bool> Capture()
        {
            await using var db = Context(); return await new EfSubscriptionCheckoutStore(db).ActivateAsync(checkoutId, "pay_synthetic", paidAt, default);
        }
        var results = await Task.WhenAll(Capture(), Capture()); Assert.All(results, result => Assert.True(result));
        await using (var db = Context())
        {
            var store = new EfSubscriptionCheckoutStore(db);
            var mismatchedReplay = await store.ActivateAsync(checkoutId, "pay_unequal_synthetic", paidAt, default);
            Assert.False(mismatchedReplay);
            Assert.False(await store.CloseUnpaidAsync(checkoutId, default, cancelled: true));
            Assert.Equal("Paid", (await store.GetAsync(checkoutId, default))!.Status);
            Assert.Equal(1, await db.PaymentTransactions.CountAsync());
            var subscription = await db.OrganisationSubscriptions.SingleAsync();
            Assert.Equal(versionId, subscription.PlanId); Assert.Equal(SubscriptionStatus.Active, subscription.Status);
            Assert.True(Math.Abs((subscription.CurrentPeriodEnd - paidAt.AddMonths(1)).TotalMilliseconds) < 1);
            var receipt = await db.PaymentTransactions.SingleAsync();
            Assert.Equal(99m, receipt.Amount);
            Assert.Equal("pay_synthetic", receipt.ProviderTransactionId);
            var version = await db.SubscriptionPlanVersions.SingleAsync(v => v.Id == versionId);
            var blocked = await new EfSubscriptionCheckoutStore(db).ClaimAsync(organisationId, version, default);
            Assert.Null(blocked.Checkout); Assert.Equal("PAID_PLAN_ALREADY_ACTIVE", blocked.ErrorCode);
        }
    }

    [Theory]
    [InlineData(false, "Expired")]
    [InlineData(true, "Cancelled")]
    public async Task CaptureAfterCheckoutClosureDoesNotWriteAnEntitlementOrReceipt(bool cancelled, string status)
    {
        database.ResetDatabase();
        await using var db = Context();
        await db.Database.MigrateAsync();
        var organisation = Organisation.Create("Synthetic checkout employer");
        var plan = SubscriptionPlan.Create("STARTER", "Starter");
        var version = plan.AddVersion(BillingInterval.Monthly, "INR", 99m);
        db.Add(organisation);
        db.Add(plan);
        await db.SaveChangesAsync();

        var store = new EfSubscriptionCheckoutStore(db);
        var claim = await store.ClaimAsync(organisation.Id, version, default);
        var checkout = Assert.IsType<PaymentCheckout>(claim.Checkout);
        await store.SaveCreationAsync(checkout.Id, new(true, "plink_closed_test", "https://rzp.io/rzp/closed"), default);
        Assert.True(await store.CloseUnpaidAsync(checkout.Id, default, cancelled: cancelled));
        Assert.True(await store.CloseUnpaidAsync(checkout.Id, default, cancelled: cancelled));

        var activated = await store.ActivateAsync(checkout.Id, "pay_closed_test", DateTime.UtcNow, default);

        Assert.False(activated);
        Assert.Equal(status, (await store.GetAsync(checkout.Id, default))!.Status);
        Assert.Empty(await db.PaymentTransactions.ToListAsync());
        Assert.Empty(await db.OrganisationSubscriptions.ToListAsync());
        var replacement = await store.ClaimAsync(organisation.Id, version, default);
        Assert.True(replacement.Created);
        Assert.NotEqual(checkout.Id, replacement.Checkout!.Id);
    }
}
