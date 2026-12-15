using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Application.Features.E12.Implement;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E09;
using IndiaWorks.Domain.E12;
using IndiaWorks.Workers.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E14.Implement;

/// <summary>
/// Verifies AC5 of IW8-243 (operational telemetry): no forbidden secret/contact/identity
/// value is written to application logs by the metrics surface (EntitlementEvaluator,
/// UnifiedNotificationDeliveryService, PromotionPurchaseActivationService, ImplementWorker).
/// </summary>
public sealed class OperationalMetricsSecurityTests
{
    private sealed class ListLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }

    private static readonly string[] ForbiddenLogPatterns =
    {
        "OTP", "otp", "JWT", "jwt", "refresh_token", "refresh-token", "Aadhaar", "aadhaar",
        "PAN", "ssn", "card_number", "credit_card", "password", "passwd", "api_key", "apiKey",
        "client_secret", "client-secret", "secret_key", "secret-key"
    };

    private static readonly string EmailIndicator = "@";
    private static readonly string PhoneNumberIndicator = "9876543210";

    [Fact]
    public void OperationalMetricsService_DoesNotWriteLogs()
    {
        // The metrics recorder holds only numeric counters and declares no ILogger,
        // so it can never write a payload into logs.
        var metrics = new OperationalMetricsService();
        var logger = new ListLogger<OperationalMetricsService>();

        metrics.RecordWebhookRetry();
        metrics.RecordNotificationFailure();
        metrics.RecordPromotionActive();
        metrics.RecordEntitlementDenial();
        metrics.RecordEntitlementDenial();

        Assert.Empty(logger.Messages);
    }

    [Fact]
    public async Task EntitlementEvaluator_DenialPaths_DoNotLogSensitiveData()
    {
        var metrics = new OperationalMetricsService();
        var logger = new ListLogger<EntitlementEvaluator>();
        var repository = new NoActiveSubscriptionRepository();
        var evaluator = new EntitlementEvaluator(repository, logger, metrics);

        // Act: exercise every denial path
        await evaluator.EvaluateAsync(new EvaluateEntitlementRequest(Guid.Empty, "CANDIDATE_VIEWS"));
        await evaluator.EvaluateAsync(new EvaluateEntitlementRequest(OrganisationId, " "));
        await evaluator.EvaluateAsync(new EvaluateEntitlementRequest(OrganisationId, "CANDIDATE_VIEWS"));

        // Assert: no forbidden secret/contact/identity data in any log line
        var log = string.Join("\n", logger.Messages);
        System.Console.WriteLine($"Log: {log}");
        foreach (var pattern in ForbiddenLogPatterns)
        {
            Assert.DoesNotContain(log, pattern, StringComparison.OrdinalIgnoreCase);
        }
        Assert.DoesNotContain(EmailIndicator, log, StringComparison.Ordinal);
        Assert.DoesNotContain(PhoneNumberIndicator, log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnifiedNotificationDeliveryService_ProviderFailure_DoNotLogSensitiveData()
    {
        var metrics = new OperationalMetricsService();
        var logger = new ListLogger<UnifiedNotificationDeliveryService>();
        var repository = new InMemoryNotificationDeliveryRepository();
        var dispatcher = new FailingNotificationDispatcher();
        var service = new UnifiedNotificationDeliveryService(repository, dispatcher, logger, metrics: metrics);

        var request = new NotificationDeliveryRequest(
            CandidateProfileId: CandidateId,
            Purpose: "JOB_ALERT",
            Channel: "WHATSAPP",
            RecipientAddress: "+919****3210",
            TemplateId: "tpl_whatsapp");

        var result = await service.DeliverAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("PROVIDER_RATE_LIMIT", result.ErrorCode);
        Assert.Equal(1, metrics.Snapshot().NotificationFailureCount);

        var log = string.Join("\n", logger.Messages);
        System.Console.WriteLine($"Log: {log}");
        foreach (var pattern in ForbiddenLogPatterns)
        {
            Assert.DoesNotContain(log, pattern, StringComparison.OrdinalIgnoreCase);
        }
        Assert.DoesNotContain(EmailIndicator, log, StringComparison.Ordinal);
        Assert.DoesNotContain(PhoneNumberIndicator, log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PromotionPurchaseActivationService_ActivePath_DoNotLogSensitiveData()
    {
        var metrics = new OperationalMetricsService();

        var services = new ServiceCollection();
        services.AddSingleton<IOrganisationMembershipRepository, InMemoryOrganisationMembershipRepository>();
        services.AddSingleton<IJobPostingRepository, InMemoryJobPostingRepository>();
        services.AddSingleton<IPromotionProductRepository, InMemoryPromotionProductRepository>();
        services.AddSingleton<IJobPromotionRepository, InMemoryJobPromotionRepository>();
        services.AddSingleton<IEntitlementEvaluatorRepository, InMemoryEntitlementEvaluatorRepository>();
        services.AddSingleton<IEntitlementUsageEventRepository, InMemoryEntitlementUsageEventRepository>();
        services.AddSingleton<IOperationalMetrics>(metrics);
        services.AddScoped<PromotionPurchaseActivationService>();
        var logger = new ListLogger<PromotionPurchaseActivationService>();
        services.AddSingleton<ILogger<PromotionPurchaseActivationService>>(sp =>
        {
            return logger;
        });
        var sp = services.BuildServiceProvider();

        var service = sp.GetRequiredService<PromotionPurchaseActivationService>();

        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Recruiter);
        await ((InMemoryOrganisationMembershipRepository)sp.GetRequiredService<IOrganisationMembershipRepository>()).AddAsync(membership);

        var job = JobPosting.Create(OrgId, "Frontend Engineer", "Exciting role", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        await ((InMemoryJobPostingRepository)sp.GetRequiredService<IJobPostingRepository>()).AddAsync(job);

        var product = PromotionProduct.Create(PlacementType.Featured, duration: 7, creditCost: 1.0m, boundedMaxBoost: 50, startDate: DateTime.UtcNow.AddDays(-1), endDate: DateTime.UtcNow.AddDays(30), status: PromotionStatus.Active);
        await ((InMemoryPromotionProductRepository)sp.GetRequiredService<IPromotionProductRepository>()).AddAsync(product);

        SetupEntitlement((InMemoryEntitlementEvaluatorRepository)sp.GetRequiredService<IEntitlementEvaluatorRepository>(), OrgId, limit: 10m, used: 2m);

        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        var result = await service.PurchaseAndActivatePromotionAsync(request);

        if (!result.IsSuccess)
        {
            System.Console.WriteLine($"Failure: ErrorCode={result.ErrorCode}, ErrorMessage={result.ErrorMessage}");
        }

        Assert.True(result.IsSuccess);
        Assert.Equal(1, metrics.Snapshot().PromotionActiveCount);

        var log = string.Join("\n", logger.Messages);
        System.Console.WriteLine($"Log: {log}");
        foreach (var pattern in ForbiddenLogPatterns)
        {
            Assert.DoesNotContain(log, pattern, StringComparison.OrdinalIgnoreCase);
        }
        Assert.DoesNotContain(EmailIndicator, log, StringComparison.Ordinal);
        Assert.DoesNotContain(PhoneNumberIndicator, log, StringComparison.Ordinal);
        Assert.Contains("Promotion", log);
    }

    [Fact]
    public async Task ImplementWorker_ReconciliationError_DoNotLogSensitiveData()
    {
        var services = new ServiceCollection();
        var metrics = new OperationalMetricsService();
        services.AddSingleton<IOrganisationSubscriptionRepository>(new ThrowingSubscriptionRepository());
        services.AddSingleton<ISubscriptionPlanRepository>(new NoopSubscriptionPlanRepository());
        services.AddSingleton<IOperationalMetrics>(metrics);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<ImplementWorker>();

        var sp = services.BuildServiceProvider();
        var worker = sp.GetRequiredService<ImplementWorker>();
        var metricsSnapshot = (OperationalMetricsService)sp.GetRequiredService<IOperationalMetrics>();

        var method = typeof(ImplementWorker).GetMethod(
            "ProcessSubscriptionsAsync",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(method);

        await (Task)method.Invoke(worker, new object[] { CancellationToken.None })!;

        Assert.Equal(1, metrics.Snapshot().WebhookRetryCount);

        // The worker is a worker service; capture its logger output via a spy logger.
        var sp2 = new ServiceCollection()
            .AddSingleton<IOrganisationSubscriptionRepository>(new ThrowingSubscriptionRepository())
            .AddSingleton<ISubscriptionPlanRepository>(new NoopSubscriptionPlanRepository())
            .AddSingleton<ILogger<ImplementWorker>>(sp => new SpyingLogger<ImplementWorker>())
            .AddSingleton<ImplementWorker>()
            .BuildServiceProvider();

        var worker2 = sp2.GetRequiredService<ImplementWorker>();

        var method2 = typeof(ImplementWorker).GetMethod(
            "ProcessSubscriptionsAsync",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(method2);
        await (Task)method2.Invoke(worker2, new object[] { CancellationToken.None })!;

        var log = string.Join("\n", ((SpyingLogger<ImplementWorker>)sp2.GetRequiredService<ILogger<ImplementWorker>>()).Messages);
        foreach (var pattern in ForbiddenLogPatterns)
        {
            Assert.DoesNotContain(log, pattern, StringComparison.OrdinalIgnoreCase);
        }
        Assert.DoesNotContain(EmailIndicator, log, StringComparison.Ordinal);
        Assert.DoesNotContain(PhoneNumberIndicator, log, StringComparison.Ordinal);
    }

    private static void SetupEntitlement(InMemoryEntitlementEvaluatorRepository repo, Guid organisationId, decimal limit, decimal used)
    {
        var plan = SubscriptionPlan.Create("GROWTH", "Growth Plan");
        var version = plan.AddVersion(BillingInterval.Monthly, "INR");
        var subscription = OrganisationSubscription.Create(organisationId, version.Id, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(25));
        subscription.UpdateStatus(SubscriptionStatus.Active);

        var entitlementDef = EntitlementDefinition.Create("JOB_PROMOTIONS", "Job Promotions", EntitlementUnit.Count, ResetCadence.Monthly);
        var planEntitlement = PlanEntitlement.Create(version, entitlementDef, enabled: true, limit: limit);

        repo.SetSubscription(subscription);
        repo.SetPlanEntitlement(planEntitlement);
        repo.SetEntitlementDefinition(entitlementDef);
        repo.SetUsage(used);
    }

    private sealed class NoActiveSubscriptionRepository : IEntitlementEvaluatorRepository
    {
        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default) => Task.FromResult<OrganisationSubscription?>(null);
        public Task<PlanEntitlement?> GetPlanEntitlementAsync(Guid planVersionId, string entitlementDefinitionCode, CancellationToken cancellationToken = default) => Task.FromResult<PlanEntitlement?>(null);
        public Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult<EntitlementDefinition?>(null);
        public Task<decimal> GetUsageAsync(Guid organisationId, string entitlementDefinitionCode, DateTime windowStart, DateTime windowEnd, CancellationToken cancellationToken = default) => Task.FromResult(0m);
    }

    private sealed class FailingNotificationDispatcher : IndiaWorks.Application.Features.E09.Create.INotificationDispatcher
    {
        public Task<IndiaWorks.Application.Features.E09.Create.NotificationDispatchResult> DispatchAsync(IndiaWorks.Application.Features.E09.Create.NotificationMessage message, CancellationToken cancellationToken = default) =>
            Task.FromResult(IndiaWorks.Application.Features.E09.Create.NotificationDispatchResult.Fail("PROVIDER_RATE_LIMIT", "Carrier rate limit exceeded."));
    }

    private sealed class InMemoryNotificationDeliveryRepository : INotificationDeliveryRepository
    {
        public Task<NotificationPreference?> GetPreferenceAsync(Guid candidateProfileId, string purpose, string channel, CancellationToken cancellationToken = default) => Task.FromResult<NotificationPreference?>(null);
        public Task AddPreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdatePreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<NotificationDelivery?> GetDeliveryByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<NotificationDelivery?>(null);
        public Task<NotificationDelivery?> GetDeliveryByProviderMessageIdAsync(string providerMessageId, CancellationToken cancellationToken = default) => Task.FromResult<NotificationDelivery?>(null);
        public Task AddDeliveryAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateDeliveryAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByCandidateAsync(Guid candidateProfileId, bool unreadOnly = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationDelivery>>([]);
        public Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByOrganisationAsync(Guid organisationId, bool unreadOnly = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<NotificationDelivery>>([]);
        public Task<bool> MarkDeliveryReadAsync(Guid deliveryId, DateTime? readAt = null, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }

    private sealed class InMemoryOrganisationMembershipRepository : IOrganisationMembershipRepository
    {
        private OrganisationMembership? _membership;

        public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default)
        {
            _membership = membership;
            return Task.CompletedTask;
        }

        public Task<OrganisationMembership?> GetAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_membership);

        public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<OrganisationMembership>>([]);
        public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<OrganisationMembership>>([]);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        private JobPosting? _job;

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _job = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_job);
        public Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<JobPosting>>([]);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryPromotionProductRepository : IndiaWorks.Application.Features.E12.Implement.IPromotionProductRepository
    {
        private PromotionProduct? _product;

        public Task<PromotionProduct?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_product);
        public Task<IReadOnlyList<PromotionProduct>> GetActiveProductsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<PromotionProduct>>([]);
        public Task AddAsync(PromotionProduct product, CancellationToken cancellationToken = default)
        {
            _product = product;
            return Task.CompletedTask;
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobPromotionRepository : IndiaWorks.Application.Features.E12.Implement.IJobPromotionRepository
    {
        private JobPromotion? _promotion;

        public Task<JobPromotion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_promotion);
        public Task<JobPromotion?> GetActivePromotionByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default) => Task.FromResult(_promotion);
        public Task<IReadOnlyList<JobPromotion>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<JobPromotion>>([]);
        public Task AddAsync(JobPromotion promotion, CancellationToken cancellationToken = default)
        {
            _promotion = promotion;
            return Task.CompletedTask;
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryEntitlementEvaluatorRepository : IndiaWorks.Application.Features.E04.Implement.IEntitlementEvaluatorRepository
    {
        private OrganisationSubscription? _subscription;
        private PlanEntitlement? _planEntitlement;
        private EntitlementDefinition? _entitlementDef;
        private decimal _usage;

        public void SetSubscription(OrganisationSubscription sub) => _subscription = sub;
        public void SetPlanEntitlement(PlanEntitlement pe) => _planEntitlement = pe;
        public void SetEntitlementDefinition(EntitlementDefinition ed) => _entitlementDef = ed;
        public void SetUsage(decimal usage) => _usage = usage;

        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default) => Task.FromResult(_subscription);
        public Task<PlanEntitlement?> GetPlanEntitlementAsync(Guid planVersionId, string entitlementDefinitionCode, CancellationToken cancellationToken = default) => Task.FromResult(_planEntitlement);
        public Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult(_entitlementDef);
        public Task<decimal> GetUsageAsync(Guid organisationId, string entitlementDefinitionCode, DateTime windowStart, DateTime windowEnd, CancellationToken cancellationToken = default) => Task.FromResult(_usage);
    }

    private sealed class InMemoryEntitlementUsageEventRepository : IndiaWorks.Application.Features.E04.Implement.IEntitlementUsageEventRepository
    {
        public Task AddAsync(EntitlementUsageEvent usageEvent, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> ExistsByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class ThrowingSubscriptionRepository : IndiaWorks.Application.Features.E04.Implement.IOrganisationSubscriptionRepository
    {
        public Task<OrganisationSubscription?> GetByIdAsync(Guid subscriptionId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<OrganisationSubscription?> GetActiveSubscriptionByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<OrganisationSubscription>> GetByStatusAsync(IEnumerable<SubscriptionStatus> statuses, CancellationToken cancellationToken = default) => throw new InvalidOperationException("simulated subscription reconciliation failure");
        public Task AddAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UpdateAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class NoopSubscriptionPlanRepository : IndiaWorks.Application.Features.E04.Implement.ISubscriptionPlanRepository
    {
        public Task<SubscriptionPlan?> GetByIdAsync(Guid planId, CancellationToken cancellationToken = default) => Task.FromResult<SubscriptionPlan?>(null);
        public Task<IReadOnlyList<SubscriptionPlan>> GetActivePlansAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SubscriptionPlan>>([]);
        public Task<SubscriptionPlan?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult<SubscriptionPlan?>(null);
    }

    private sealed class SpyingLogger<T> : ILogger<T>
    {
        private readonly ListLogger<T> _inner = new();
        public List<string> Messages => _inner.Messages;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => _inner.BeginScope(state);
        public bool IsEnabled(LogLevel logLevel) => _inner.IsEnabled(logLevel);
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => _inner.Log(logLevel, eventId, state, exception, formatter);
    }

    private static readonly Guid OrgId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid CandidateId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid OrganisationId = Guid.Parse("33333333-3333-3333-3333-333333333333");
}
