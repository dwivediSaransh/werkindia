using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E04;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.IntegrationTests.Database.E04;
public sealed class PaymentCheckoutStoreTests
{
    [Fact]
    public async Task ConcurrentCheckoutAndCaptureAreDurableIdempotentAndPreserveTheQuotedPrice()
    {
        var database = "IndiaWorks_Checkout_" + Guid.NewGuid().ToString("N");
        var master = new SqlConnectionStringBuilder { DataSource = "lpc:localhost", InitialCatalog = "master", IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        await using (var connection = new SqlConnection(master)) { await connection.OpenAsync(); await using var command = connection.CreateCommand(); command.CommandText = $"CREATE DATABASE [{database}]"; await command.ExecuteNonQueryAsync(); }
        var target = new SqlConnectionStringBuilder(master) { InitialCatalog = database }.ConnectionString;
        AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(target).Options);
        try
        {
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
                Assert.Equal(1, await db.PaymentTransactions.CountAsync());
                var subscription = await db.OrganisationSubscriptions.SingleAsync();
                Assert.Equal(versionId, subscription.PlanId); Assert.Equal(SubscriptionStatus.Active, subscription.Status);
                Assert.True(Math.Abs((subscription.CurrentPeriodEnd - paidAt.AddMonths(1)).TotalMilliseconds) < 1);
                Assert.Equal(99m, (await db.PaymentTransactions.SingleAsync()).Amount);
                var version = await db.SubscriptionPlanVersions.SingleAsync(v => v.Id == versionId);
                var blocked = await new EfSubscriptionCheckoutStore(db).ClaimAsync(organisationId, version, default);
                Assert.Null(blocked.Checkout); Assert.Equal("PAID_PLAN_ALREADY_ACTIVE", blocked.ErrorCode);
            }
        }
        finally
        {
            SqlConnection.ClearAllPools();
            if (!System.Text.RegularExpressions.Regex.IsMatch(database, "^IndiaWorks_Checkout_[a-f0-9]{32}$")) throw new InvalidOperationException("Unsafe test database name.");
            await using var connection = new SqlConnection(master); await connection.OpenAsync(); await using var command = connection.CreateCommand(); command.CommandText = $"ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{database}]"; await command.ExecuteNonQueryAsync();
        }
    }
}
