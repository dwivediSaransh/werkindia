using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E04;
using IndiaWorks.Workers.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Workers;

public class ImplementWorkerTests
{
    [Fact]
    public async Task ImplementWorker_RecordsOperationalMetrics_WebhookRetryOnReconciliationError()
    {
        // IW8-243: a subscription reconciliation failure must increment WebhookRetryCount via the real recorder.
        // The failure is raised inside the reconciliation try-block (GetByStatusAsync) so
        // ProcessSubscriptionsAsync catches it and records, mirroring a transient reconciliation
        // error that the worker retries. This mirrors how a transient webhook-derived
        // reconciliation failure surfaces as a webhook retry in production.
        var services = new ServiceCollection();
        services.AddSingleton<IOrganisationSubscriptionRepository>(new ThrowingSubscriptionRepository());
        services.AddSingleton<ISubscriptionPlanRepository>(new NoopSubscriptionPlanRepository());
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IOperationalMetrics, OperationalMetricsService>();
        services.AddSingleton<ImplementWorker>();

        var sp = services.BuildServiceProvider();
        var worker = sp.GetRequiredService<ImplementWorker>();
        var metrics = (OperationalMetricsService)sp.GetRequiredService<IOperationalMetrics>();

        var method = typeof(ImplementWorker).GetMethod(
            "ProcessSubscriptionsAsync",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(method);

        await (Task)(method.Invoke(worker, new object[] { CancellationToken.None })!);

        Assert.Equal(1, metrics.Snapshot().WebhookRetryCount);
    }

    private sealed class ThrowingSubscriptionRepository : IOrganisationSubscriptionRepository
    {
        public Task<OrganisationSubscription?> GetByIdAsync(Guid subscriptionId, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
        public Task<OrganisationSubscription?> GetActiveSubscriptionByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
        public Task<IReadOnlyList<OrganisationSubscription>> GetByStatusAsync(IEnumerable<SubscriptionStatus> statuses, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("simulated subscription reconciliation failure");
        public Task AddAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
        public Task UpdateAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    private sealed class NoopSubscriptionPlanRepository : ISubscriptionPlanRepository
    {
        public Task<SubscriptionPlan?> GetByIdAsync(Guid planId, CancellationToken cancellationToken = default) =>
            Task.FromResult<SubscriptionPlan?>(null);
        public Task<IReadOnlyList<SubscriptionPlan>> GetActivePlansAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SubscriptionPlan>>(Array.Empty<SubscriptionPlan>());
        public Task<SubscriptionPlan?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) =>
            Task.FromResult<SubscriptionPlan?>(null);
    }

    private sealed class MockOrganisationSubscriptionRepository : IOrganisationSubscriptionRepository
    {
        private readonly List<OrganisationSubscription> _subscriptions = new();
        public List<OrganisationSubscription> Updated = new();
        public int SaveChangesCalled = 0;

        public Task<OrganisationSubscription?> GetByIdAsync(Guid subscriptionId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<OrganisationSubscription?> GetActiveSubscriptionByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task<IReadOnlyList<OrganisationSubscription>> GetByStatusAsync(IEnumerable<SubscriptionStatus> statuses, CancellationToken cancellationToken = default)
        {
            var list = _subscriptions.Where(s => statuses.Contains(s.Status)).ToList();
            return Task.FromResult<IReadOnlyList<OrganisationSubscription>>(list);
        }

        public Task AddAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default)
        {
            _subscriptions.Add(subscription);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default)
        {
            Updated.Add(subscription);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCalled++;
            return Task.CompletedTask;
        }

        // Helper method used in the test.
        public void AddSubscription(OrganisationSubscription subscription)
        {
            _subscriptions.Add(subscription);
        }
    }

    private sealed class MockSubscriptionPlanRepository : ISubscriptionPlanRepository
    {
        private readonly Dictionary<Guid, SubscriptionPlan> _plans = new();

        public Task<SubscriptionPlan?> GetByIdAsync(Guid planId, CancellationToken cancellationToken = default)
        {
            if (_plans.TryGetValue(planId, out var plan))
                return Task.FromResult<SubscriptionPlan?>(plan);
            return Task.FromResult<SubscriptionPlan?>(null);
        }

        public Task<IReadOnlyList<SubscriptionPlan>> GetActivePlansAsync(CancellationToken cancellationToken = default)
        {
            // For simplicity, return all plans as active.
            return Task.FromResult<IReadOnlyList<SubscriptionPlan>>(_plans.Values.ToList());
        }

        public Task<SubscriptionPlan?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public void AddPlan(SubscriptionPlan plan)
        {
            _plans[plan.Id] = plan;
        }
    }

    [Fact]
    public async Task Worker_ProcessRenewalAsync_ExpiresWithoutVerifiedPayment()
    {
        // Arrange
        var services = new ServiceCollection();
        var subscriptionRepo = new MockOrganisationSubscriptionRepository();
        var planRepo = new MockSubscriptionPlanRepository();

        // Create a plan with monthly interval
        var plan = SubscriptionPlan.Create("plan_monthly", "Monthly Plan");
        plan.AddVersion(BillingInterval.Monthly, "USD", 1000);
        planRepo.AddPlan(plan);

        var endedAt = DateTime.UtcNow.AddDays(-1);
        // Create an active subscription that ended yesterday
        var sub = OrganisationSubscription.Create(
            organisationId: Guid.NewGuid(),
            planId: plan.Id,
            currentPeriodStart: endedAt.AddDays(-30),
            currentPeriodEnd: endedAt);
        // The status is Active? Actually Create sets Trialing. We need to set to Active.
        sub.UpdateStatus(SubscriptionStatus.Active);
        subscriptionRepo.AddSubscription(sub);

        services.AddSingleton<IOrganisationSubscriptionRepository>(subscriptionRepo);
        services.AddSingleton<ISubscriptionPlanRepository>(planRepo);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<ImplementWorker>();

        var serviceProvider = services.BuildServiceProvider();
        var worker = serviceProvider.GetRequiredService<ImplementWorker>();

        // Act: Invoke the private ProcessRenewalAsync method
        var workerType = typeof(ImplementWorker);
        var processMethod = workerType.GetMethod(
            "ProcessRenewalAsync",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(processMethod);

        using var cts = new CancellationTokenSource();
        var task = (Task?)processMethod.Invoke(worker, new object[] { sub, planRepo, subscriptionRepo, cts.Token });
        Assert.NotNull(task);
        await task!;

        // Assert
        Assert.Single(subscriptionRepo.Updated);
        var updatedSub = subscriptionRepo.Updated[0];
        Assert.Equal(sub.Id, updatedSub.Id);
        // Period should have been updated: new period starts at old end, ends at old end + 1 month
        Assert.Equal(endedAt.AddDays(-30), updatedSub.CurrentPeriodStart);
        Assert.Equal(endedAt, updatedSub.CurrentPeriodEnd);
        // Status should remain Active
        Assert.Equal(SubscriptionStatus.Expired, updatedSub.Status);
        Assert.Equal(1, subscriptionRepo.SaveChangesCalled);
    }

    [Fact]
    public async Task Worker_ProcessPastDueGraceAsync_UpdatesStatusToSuspended()
    {
        // Arrange
        var services = new ServiceCollection();
        var subscriptionRepo = new MockOrganisationSubscriptionRepository();

        // Create a past-due subscription that is older than grace period (3 days)
        var sub = OrganisationSubscription.Create(
            organisationId: Guid.NewGuid(),
            planId: Guid.NewGuid(),
            currentPeriodStart: DateTime.UtcNow.AddDays(-10),
            currentPeriodEnd: DateTime.UtcNow.AddDays(-5)); // ended 5 days ago
        sub.UpdateStatus(SubscriptionStatus.PastDue);
        // Set UpdatedAt to be more than grace period ago
        sub.GetType().GetProperty("UpdatedAt")?.SetValue(sub, DateTime.UtcNow.AddDays(-4)); // 4 days ago
        subscriptionRepo.AddSubscription(sub);

        services.AddSingleton<IOrganisationSubscriptionRepository>(subscriptionRepo);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<ImplementWorker>();

        var serviceProvider = services.BuildServiceProvider();
        var worker = serviceProvider.GetRequiredService<ImplementWorker>();

        // Act: Invoke the private ProcessPastDueGraceAsync method
        var workerType = typeof(ImplementWorker);
        var processMethod = workerType.GetMethod(
            "ProcessPastDueGraceAsync",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(processMethod);

        using var cts = new CancellationTokenSource();
        await ((Task?)processMethod.Invoke(worker, new object[] { sub, subscriptionRepo, cts.Token }))!;

        // Assert
        Assert.Single(subscriptionRepo.Updated);
        var updatedSub = subscriptionRepo.Updated[0];
        Assert.Equal(sub.Id, updatedSub.Id);
        Assert.Equal(SubscriptionStatus.Suspended, updatedSub.Status);
        Assert.Equal(1, subscriptionRepo.SaveChangesCalled);
    }

    [Fact]
    public async Task Worker_ProcessCancellationAtPeriodEndAsync_UpdatesStatusToCancelled()
    {
        // Arrange
        var services = new ServiceCollection();
        var subscriptionRepo = new MockOrganisationSubscriptionRepository();

        // Create a subscription with CancelAtPeriodEnd true that ended yesterday
        var sub = OrganisationSubscription.Create(
            organisationId: Guid.NewGuid(),
            planId: Guid.NewGuid(),
            currentPeriodStart: DateTime.UtcNow.AddDays(-30),
            currentPeriodEnd: DateTime.UtcNow.AddDays(-1)); // ended yesterday
        sub.UpdateStatus(SubscriptionStatus.CancelAtPeriodEnd);
        sub.SetCancelAtPeriodEnd(true);
        subscriptionRepo.AddSubscription(sub);

        services.AddSingleton<IOrganisationSubscriptionRepository>(subscriptionRepo);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<ImplementWorker>();

        var serviceProvider = services.BuildServiceProvider();
        var worker = serviceProvider.GetRequiredService<ImplementWorker>();

        // Act: Invoke the private ProcessCancellationAtPeriodEndAsync method
        var workerType = typeof(ImplementWorker);
        var processMethod = workerType.GetMethod(
            "ProcessCancellationAtPeriodEndAsync",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(processMethod);

        using var cts = new CancellationTokenSource();
        await ((Task?)processMethod.Invoke(worker, new object[] { sub, subscriptionRepo, cts.Token }))!;

        // Assert
        Assert.Single(subscriptionRepo.Updated);
        var updatedSub = subscriptionRepo.Updated[0];
        Assert.Equal(sub.Id, updatedSub.Id);
        Assert.Equal(SubscriptionStatus.Cancelled, updatedSub.Status);
        Assert.False(updatedSub.CancelAtPeriodEnd); // flag cleared
        Assert.Equal(1, subscriptionRepo.SaveChangesCalled);
    }
}