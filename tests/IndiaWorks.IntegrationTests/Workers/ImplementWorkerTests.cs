using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E04;
using IndiaWorks.IntegrationTests.Database;
using IndiaWorks.Workers.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.IntegrationTests.Workers;

public sealed class ImplementWorkerTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task ReconcilesOnlyDueStatesAndPreservesPeriodsAndEntitlementBoundaries()
    {
        database.ResetDatabase();
        var now = DateTime.UtcNow;
        var starts = now.AddMonths(-1);
        var future = now.AddDays(7);
        var cases = new[]
        {
            new Transition(SubscriptionStatus.Active, now, SubscriptionStatus.Expired),
            new Transition(SubscriptionStatus.Trialing, now, SubscriptionStatus.Expired),
            new Transition(SubscriptionStatus.Active, future, SubscriptionStatus.Active, CancelAtEnd: true),
            new Transition(SubscriptionStatus.Active, now, SubscriptionStatus.Cancelled, CancelAtEnd: true),
            new Transition(SubscriptionStatus.CancelAtPeriodEnd, now, SubscriptionStatus.Cancelled),
            new Transition(SubscriptionStatus.Suspended, now, SubscriptionStatus.Cancelled, CancelAtEnd: true),
            new Transition(SubscriptionStatus.PastDue, now.AddDays(-4), SubscriptionStatus.Suspended, UpdatedAt: now.AddDays(-3)),
            new Transition(SubscriptionStatus.PastDue, now.AddDays(-2), SubscriptionStatus.PastDue, UpdatedAt: now.AddDays(-2)),
            new Transition(SubscriptionStatus.PastDue, now.AddDays(-4), SubscriptionStatus.Suspended),
            new Transition(SubscriptionStatus.PastDue, now.AddDays(-4), SubscriptionStatus.Cancelled,
                CancelAtEnd: true, UpdatedAt: now.AddDays(-2)),
            new Transition(SubscriptionStatus.Cancelled, now, SubscriptionStatus.Cancelled),
        };

        var plan = PaidPlan();
        var version = plan.Versions.Single();
        var ids = new List<Guid>();
        await using (var seed = Context())
        {
            await seed.Database.MigrateAsync();
            seed.Add(plan);
            for (var index = 0; index < cases.Length; index++)
            {
                var scenario = cases[index];
                var organisation = Organisation.Create($"Synthetic reconciliation tenant {index}");
                var subscription = OrganisationSubscription.Create(organisation.Id, version.Id, starts, scenario.End);
                subscription.UpdateStatus(scenario.Initial);
                subscription.SetCancelAtPeriodEnd(scenario.CancelAtEnd);
                seed.AddRange(organisation, subscription);
                ids.Add(organisation.Id);
            }
            await seed.SaveChangesAsync();

            for (var index = 0; index < cases.Length; index++)
            {
                var organisationId = ids[index];
                var updatedAt = cases[index].UpdatedAt;
                await seed.OrganisationSubscriptions.Where(s => s.OrganisationId == organisationId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.UpdatedAt, updatedAt));
            }
        }

        await ReconcileAsync(now);
        await ReconcileAsync(now.AddMinutes(1));

        await using var saved = Context();
        var entitlements = new EfEntitlementEvaluatorRepository(saved);
        var subscriptions = await saved.OrganisationSubscriptions.ToDictionaryAsync(s => s.OrganisationId);
        for (var index = 0; index < cases.Length; index++)
        {
            var scenario = cases[index];
            var row = subscriptions[ids[index]];
            Assert.Equal(scenario.Expected, row.Status);
            Assert.Equal(scenario.End, row.CurrentPeriodEnd);
            Assert.Equal(starts, row.CurrentPeriodStart);
            Assert.Equal(version.Id, row.PlanId);
            Assert.Equal(scenario.CancelAtEnd && scenario.Expected != SubscriptionStatus.Cancelled, row.CancelAtPeriodEnd);
            Assert.Equal(scenario.Expected == scenario.Initial ? scenario.UpdatedAt : now, row.UpdatedAt);
            var active = await entitlements.GetActiveSubscriptionAsync(row.OrganisationId);
            Assert.Equal(scenario.Expected == SubscriptionStatus.Active, active is not null);
        }
        Assert.Empty(await saved.PaymentTransactions.ToListAsync());
    }

    [Fact]
    public async Task ReconciliationAndFulfillmentPreserveThePaidPeriodAndSingleReceipt()
    {
        database.ResetDatabase();
        var paidAt = DateTime.UtcNow;
        var plan = PaidPlan();
        var version = plan.Versions.Single();
        var organisation = Organisation.Create("Synthetic renewal tenant");
        var subscription = OrganisationSubscription.Create(organisation.Id, version.Id, paidAt.AddMonths(-1), paidAt.AddMinutes(-1));
        subscription.UpdateStatus(SubscriptionStatus.Active);
        subscription.SetCancelAtPeriodEnd(true);
        var checkout = PaymentCheckout.Create(organisation.Id, version.Id, 99m, "INR", paidAt.AddMinutes(-2));
        checkout.Open("plink_worker_test", "https://rzp.io/rzp/worker-test");

        await using (var seed = Context())
        {
            await seed.Database.MigrateAsync();
            seed.AddRange(organisation, plan, subscription, checkout);
            await seed.SaveChangesAsync();
        }

        async Task CaptureAsync()
        {
            await using var db = Context();
            Assert.True(await new EfSubscriptionCheckoutStore(db).ActivateAsync(
                checkout.Id, "pay_worker_test", paidAt, CancellationToken.None));
        }

        await Task.WhenAll(ReconcileAsync(paidAt), CaptureAsync());
        await ReconcileAsync(paidAt.AddHours(1));
        await CaptureAsync();

        await using var saved = Context();
        var renewed = await saved.OrganisationSubscriptions.SingleAsync();
        Assert.Equal(SubscriptionStatus.Active, renewed.Status);
        Assert.False(renewed.CancelAtPeriodEnd);
        Assert.Equal(paidAt, renewed.CurrentPeriodStart);
        Assert.Equal(paidAt.AddMonths(1), renewed.CurrentPeriodEnd);
        Assert.Equal(version.Id, renewed.PlanId);
        Assert.Single(await saved.PaymentTransactions.ToListAsync());
        Assert.NotNull(await new EfEntitlementEvaluatorRepository(saved).GetActiveSubscriptionAsync(organisation.Id));
    }

    private AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(database.ConnectionString).Options);

    private async Task ReconcileAsync(DateTime now)
    {
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddScoped(_ => Context())
            .AddScoped<IOrganisationSubscriptionRepository, EfOrganisationSubscriptionRepository>()
            .AddScoped<SubscriptionReconciliationService>()
            .AddSingleton<TimeProvider>(new FixedClock(now))
            .AddSingleton<ImplementWorker>()
            .BuildServiceProvider();
        await provider.GetRequiredService<ImplementWorker>().ReconcileOnceAsync(CancellationToken.None);
    }

    private static SubscriptionPlan PaidPlan()
    {
        var plan = SubscriptionPlan.Create("FIXTURE_WORKER", "Synthetic worker plan");
        plan.AddVersion(BillingInterval.Monthly, "INR", 99m);
        return plan;
    }

    private sealed class FixedClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now);
    }

    private sealed record Transition(SubscriptionStatus Initial, DateTime End, SubscriptionStatus Expected,
        bool CancelAtEnd = false, DateTime? UpdatedAt = null);
}
