using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E12.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E12;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E12;

public sealed class ImplementTests
{
    [Fact]
    public async Task PromotionPurchaseActivationService_RecordsOperationalMetrics_PromotionActiveOnSuccess()
    {
        // IW8-243: a successfully activated promotion must increment PromotionActiveCount via the real recorder.
        var metrics = new IndiaWorks.Application.Features.E14.Implement.OperationalMetricsService();

        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Recruiter);
        await _membershipRepo.AddAsync(membership);

        var job = JobPosting.Create(OrgId, "Frontend Engineer", "Exciting role", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        await _jobPostingRepo.AddAsync(job);

        var product = PromotionProduct.Create(
            PlacementType.Featured,
            duration: 7,
            creditCost: 1.0m,
            boundedMaxBoost: 50,
            startDate: DateTime.UtcNow.AddDays(-1),
            endDate: DateTime.UtcNow.AddDays(30),
            status: PromotionStatus.Active);
        await _productRepo.AddAsync(product);

        SetupEntitlement(OrgId, limit: 10m, used: 2m);

        var evaluator = new EntitlementEvaluator(_entitlementRepo, NullLogger<EntitlementEvaluator>.Instance);
        var service = new PromotionPurchaseActivationService(
            _membershipRepo,
            _jobPostingRepo,
            _productRepo,
            _promotionRepo,
            evaluator,
            _usageRepo,
            NullLogger<PromotionPurchaseActivationService>.Instance,
            metrics);

        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        var result = await service.PurchaseAndActivatePromotionAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, metrics.Snapshot().PromotionActiveCount);
    }

    private static readonly Guid OrgId = Guid.NewGuid();
    private static readonly Guid OtherOrgId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private readonly InMemoryOrganisationMembershipRepository _membershipRepo = new();
    private readonly InMemoryJobPostingRepository _jobPostingRepo = new();
    private readonly InMemoryPromotionProductRepository _productRepo = new();
    private readonly InMemoryJobPromotionRepository _promotionRepo = new();
    private readonly InMemoryEntitlementEvaluatorRepository _entitlementRepo = new();
    private readonly InMemoryEntitlementUsageEventRepository _usageRepo = new();

    private PromotionPurchaseActivationService CreateService(bool withEntitlement = true)
    {
        EntitlementEvaluator? evaluator = null;
        if (withEntitlement)
        {
            evaluator = new EntitlementEvaluator(_entitlementRepo, NullLogger<EntitlementEvaluator>.Instance);
        }

        return new PromotionPurchaseActivationService(
            _membershipRepo,
            _jobPostingRepo,
            _productRepo,
            _promotionRepo,
            evaluator,
            _usageRepo,
            NullLogger<PromotionPurchaseActivationService>.Instance);
    }

    private void SetupEntitlement(Guid organisationId, decimal limit = 10m, decimal used = 0m)
    {
        var plan = SubscriptionPlan.Create("GROWTH", "Growth Plan");
        var version = plan.AddVersion(BillingInterval.Monthly, "INR");

        var subscription = OrganisationSubscription.Create(
            organisationId,
            version.Id,
            DateTime.UtcNow.AddDays(-5),
            DateTime.UtcNow.AddDays(25));
        subscription.UpdateStatus(SubscriptionStatus.Active);

        var entitlementDef = EntitlementDefinition.Create(
            PromotionPurchaseActivationService.PromotionEntitlementCode,
            "Job Promotions",
            EntitlementUnit.Count,
            ResetCadence.Monthly);

        var planEntitlement = PlanEntitlement.Create(
            version,
            entitlementDef,
            enabled: true,
            limit: limit);

        _entitlementRepo.SetSubscription(subscription);
        _entitlementRepo.SetPlanEntitlement(planEntitlement);
        _entitlementRepo.SetEntitlementDefinition(entitlementDef);
        _entitlementRepo.SetUsage(used);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_HappyPath_SchedulesAndActivatesPromotion()
    {
        // Arrange
        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Recruiter);
        await _membershipRepo.AddAsync(membership);

        var job = JobPosting.Create(OrgId, "Frontend Engineer", "Exciting role", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        await _jobPostingRepo.AddAsync(job);

        var product = PromotionProduct.Create(
            PlacementType.Featured,
            duration: 7,
            creditCost: 1.0m,
            boundedMaxBoost: 50,
            startDate: DateTime.UtcNow.AddDays(-1),
            endDate: DateTime.UtcNow.AddDays(30),
            status: PromotionStatus.Active);
        await _productRepo.AddAsync(product);

        SetupEntitlement(OrgId, limit: 10m, used: 2m);

        var service = CreateService(withEntitlement: true);
        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        // Act
        var result = await service.PurchaseAndActivatePromotionAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.ErrorCode);
        Assert.NotNull(result.Promotion);
        Assert.Equal(job.Id, result.Promotion.JobPostingId);
        Assert.Equal(product.Id, result.Promotion.PromotionProductId);
        Assert.Equal(PromotionStatus.Active, result.Promotion.Status);
        Assert.True(result.Promotion.EndDate > result.Promotion.StartDate);

        // Verify persisted in repository
        var persisted = await _promotionRepo.GetByIdAsync(result.Promotion.Id);
        Assert.NotNull(persisted);
        Assert.Equal(PromotionStatus.Active, persisted.Status);
        Assert.Single(_usageRepo.RecordedEvents);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_WhenActorLacksMembership_ReturnsForbidden()
    {
        // Arrange
        var job = JobPosting.Create(OrgId, "Backend Engineer", "Role description", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        await _jobPostingRepo.AddAsync(job);

        var product = PromotionProduct.Create(PlacementType.Premium, 7, 1m, 30, null, null, PromotionStatus.Active);
        await _productRepo.AddAsync(product);

        var service = CreateService();
        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: OtherUserId); // Not a member

        // Act
        var result = await service.PurchaseAndActivatePromotionAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(PromotionErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_WhenActorCannotManageJobs_ReturnsForbidden()
    {
        // Arrange - Viewer cannot manage jobs
        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Viewer);
        await _membershipRepo.AddAsync(membership);

        var job = JobPosting.Create(OrgId, "QA Tester", "Role description", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        await _jobPostingRepo.AddAsync(job);

        var product = PromotionProduct.Create(PlacementType.Standard, 7, 1m, 20, null, null, PromotionStatus.Active);
        await _productRepo.AddAsync(product);

        var service = CreateService();
        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        // Act
        var result = await service.PurchaseAndActivatePromotionAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(PromotionErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_WhenJobBelongsToDifferentOrg_ReturnsForbidden()
    {
        // Arrange
        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Admin);
        await _membershipRepo.AddAsync(membership);

        // Job belongs to OtherOrgId
        var job = JobPosting.Create(OtherOrgId, "DevOps", "Desc", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        await _jobPostingRepo.AddAsync(job);

        var product = PromotionProduct.Create(PlacementType.Premium, 7, 1m, 20, null, null, PromotionStatus.Active);
        await _productRepo.AddAsync(product);

        var service = CreateService();
        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        // Act
        var result = await service.PurchaseAndActivatePromotionAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(PromotionErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_WhenJobNotPublished_ReturnsJobNotPromotable()
    {
        // Arrange
        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Recruiter);
        await _membershipRepo.AddAsync(membership);

        // Job is still in Draft state
        var job = JobPosting.Create(OrgId, "Draft Job", "Desc", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(job);

        var product = PromotionProduct.Create(PlacementType.Featured, 7, 1m, 20, null, null, PromotionStatus.Active);
        await _productRepo.AddAsync(product);

        var service = CreateService();
        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        // Act
        var result = await service.PurchaseAndActivatePromotionAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(PromotionErrorCodes.JobNotPromotable, result.ErrorCode);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_WhenJobExpired_ReturnsJobNotPromotable()
    {
        // Arrange
        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Recruiter);
        await _membershipRepo.AddAsync(membership);

        // Job is expired
        var job = JobPosting.Create(OrgId, "Expired Job", "Desc", EngagementMode.FullTime, expiresAt: DateTime.UtcNow.AddMinutes(-5));
        job.Submit();
        job.Publish();
        await _jobPostingRepo.AddAsync(job);

        var product = PromotionProduct.Create(PlacementType.Featured, 7, 1m, 20, null, null, PromotionStatus.Active);
        await _productRepo.AddAsync(product);

        var service = CreateService();
        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        // Act
        var result = await service.PurchaseAndActivatePromotionAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(PromotionErrorCodes.JobNotPromotable, result.ErrorCode);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_WhenProductInactive_ReturnsValidationFailed()
    {
        // Arrange
        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Recruiter);
        await _membershipRepo.AddAsync(membership);

        var job = JobPosting.Create(OrgId, "Engineer", "Desc", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        await _jobPostingRepo.AddAsync(job);

        // Inactive product
        var product = PromotionProduct.Create(PlacementType.Featured, 7, 1m, 20, null, null, PromotionStatus.Inactive);
        await _productRepo.AddAsync(product);

        var service = CreateService();
        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        // Act
        var result = await service.PurchaseAndActivatePromotionAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(PromotionErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_WhenActivePromotionAlreadyExists_ReturnsValidationFailed()
    {
        // Arrange
        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Recruiter);
        await _membershipRepo.AddAsync(membership);

        var job = JobPosting.Create(OrgId, "Engineer", "Desc", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        await _jobPostingRepo.AddAsync(job);

        var product = PromotionProduct.Create(PlacementType.Featured, 7, 1m, 20, null, null, PromotionStatus.Active);
        await _productRepo.AddAsync(product);

        // Existing active promotion
        var existingPromo = JobPromotion.Create(job.Id, product.Id, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(6), PromotionStatus.Active);
        await _promotionRepo.AddAsync(existingPromo);

        var service = CreateService();
        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        // Act
        var result = await service.PurchaseAndActivatePromotionAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(PromotionErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_WhenPromotionCreditExhausted_ReturnsPromotionCreditExhausted()
    {
        // Arrange
        var membership = OrganisationMembership.Create(OrgId, UserId, OrganisationRole.Recruiter);
        await _membershipRepo.AddAsync(membership);

        var job = JobPosting.Create(OrgId, "Engineer", "Desc", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        await _jobPostingRepo.AddAsync(job);

        var product = PromotionProduct.Create(PlacementType.Featured, 7, creditCost: 5m, 20, null, null, PromotionStatus.Active);
        await _productRepo.AddAsync(product);

        // Limit is 5, already used 5 (remaining 0)
        SetupEntitlement(OrgId, limit: 5m, used: 5m);

        var service = CreateService(withEntitlement: true);
        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: OrgId,
            JobPostingId: job.Id,
            PromotionProductId: product.Id,
            CallerUserId: UserId);

        // Act
        var result = await service.PurchaseAndActivatePromotionAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(PromotionErrorCodes.PromotionCreditExhausted, result.ErrorCode);
    }

    [Fact]
    public async Task PurchaseAndActivatePromotionAsync_WhenEmptyFields_ReturnsValidationFailed()
    {
        var service = CreateService();

        var res1 = await service.PurchaseAndActivatePromotionAsync(
            new PromotionPurchaseActivationRequest(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
        Assert.Equal(PromotionErrorCodes.ValidationFailed, res1.ErrorCode);

        var res2 = await service.PurchaseAndActivatePromotionAsync(
            new PromotionPurchaseActivationRequest(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid()));
        Assert.Equal(PromotionErrorCodes.ValidationFailed, res2.ErrorCode);

        var res3 = await service.PurchaseAndActivatePromotionAsync(
            new PromotionPurchaseActivationRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Guid.NewGuid()));
        Assert.Equal(PromotionErrorCodes.ValidationFailed, res3.ErrorCode);

        var res4 = await service.PurchaseAndActivatePromotionAsync(
            new PromotionPurchaseActivationRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Empty));
        Assert.Equal(PromotionErrorCodes.ValidationFailed, res4.ErrorCode);
    }

    // --- In-Memory Test Doubles ---

    private sealed class InMemoryOrganisationMembershipRepository : IOrganisationMembershipRepository
    {
        private readonly List<OrganisationMembership> _memberships = new();

        public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default)
        {
            _memberships.Add(membership);
            return Task.CompletedTask;
        }

        public Task<OrganisationMembership?> GetAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_memberships.FirstOrDefault(m =>
                m.OrganisationId == organisationId && m.UserAccountId == userAccountId));
        }

        public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<OrganisationMembership>>(
                _memberships.Where(m => m.UserAccountId == userAccountId).ToList());
        }

        public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<OrganisationMembership>>(
                _memberships.Where(m => m.OrganisationId == organisationId).ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        private readonly List<JobPosting> _jobs = new();

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _jobs.Add(jobPosting);
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_jobs.FirstOrDefault(j => j.Id == id));
        }

        public Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<JobPosting>>(
                _jobs.Where(j => j.Status == DraftStatus.Published).Take(limit).ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryPromotionProductRepository : IPromotionProductRepository
    {
        private readonly List<PromotionProduct> _products = new();

        public Task<PromotionProduct?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_products.FirstOrDefault(p => p.Id == id));
        }

        public Task<IReadOnlyList<PromotionProduct>> GetActiveProductsAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<PromotionProduct>>(
                _products.Where(p => p.Status == PromotionStatus.Active).ToList());
        }

        public Task AddAsync(PromotionProduct product, CancellationToken cancellationToken = default)
        {
            _products.Add(product);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobPromotionRepository : IJobPromotionRepository
    {
        private readonly List<JobPromotion> _promotions = new();

        public Task<JobPromotion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_promotions.FirstOrDefault(p => p.Id == id));
        }

        public Task<JobPromotion?> GetActivePromotionByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_promotions.FirstOrDefault(p =>
                p.JobPostingId == jobPostingId &&
                p.Status == PromotionStatus.Active &&
                p.EndDate >= DateTime.UtcNow));
        }

        public Task<IReadOnlyList<JobPromotion>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<JobPromotion>>(
                _promotions.Where(p => p.JobPostingId == jobPostingId).ToList());
        }

        public Task AddAsync(JobPromotion promotion, CancellationToken cancellationToken = default)
        {
            _promotions.Add(promotion);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryEntitlementEvaluatorRepository : IEntitlementEvaluatorRepository
    {
        private OrganisationSubscription? _subscription;
        private PlanEntitlement? _planEntitlement;
        private EntitlementDefinition? _entitlementDef;
        private decimal _usage;

        public void SetSubscription(OrganisationSubscription sub) => _subscription = sub;
        public void SetPlanEntitlement(PlanEntitlement pe) => _planEntitlement = pe;
        public void SetEntitlementDefinition(EntitlementDefinition ed) => _entitlementDef = ed;
        public void SetUsage(decimal usage) => _usage = usage;

        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_subscription);
        }

        public Task<PlanEntitlement?> GetPlanEntitlementAsync(Guid planVersionId, string entitlementDefinitionCode, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_planEntitlement);
        }

        public Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(string code, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_entitlementDef);
        }

        public Task<decimal> GetUsageAsync(Guid organisationId, string entitlementDefinitionCode, DateTime windowStart, DateTime windowEnd, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_usage);
        }
    }

    private sealed class InMemoryEntitlementUsageEventRepository : IEntitlementUsageEventRepository
    {
        public List<EntitlementUsageEvent> RecordedEvents { get; } = new();

        public Task AddAsync(EntitlementUsageEvent usageEvent, CancellationToken cancellationToken = default)
        {
            RecordedEvents.Add(usageEvent);
            return Task.CompletedTask;
        }
    public Task<bool> ExistsByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(RecordedEvents.Any(e => e.IdempotencyKey == idempotencyKey));
    }


    }
}
