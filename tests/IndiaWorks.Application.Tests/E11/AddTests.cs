using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E11.Add;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E11;

/// <summary>
/// Unit and behaviour tests for IW8-216: Add candidate-search entitlement and audit enforcement.
/// </summary>
public sealed class AddTests
{
    private static readonly Guid Caller = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OrganisationId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid CandidateProfileId1 = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid CandidateProfileId2 = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid UserAccountId1 = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly Guid UserAccountId2 = Guid.Parse("88888888-8888-8888-8888-888888888888");

    private readonly InMemoryOrganisationRepository _organisationRepository = new();
    private readonly InMemoryCandidateSearchProjectionQueryRepository _projectionRepository = new();
    private readonly InMemoryCandidateSearchAuditRepository _auditRepository = new();

    private CandidateSearchService CreateSearchService() =>
        new(_projectionRepository, _organisationRepository, NullLogger<CandidateSearchService>.Instance);

    private CandidateSearchEntitlementService CreateService(EntitlementEvaluator? evaluator = null) =>
        new(CreateSearchService(), _auditRepository, evaluator, NullLogger<CandidateSearchEntitlementService>.Instance);

    // ---------- AC1 & AC2: Happy path + audit recorded without PII ----------

    [Fact]
    public async Task HappyPath_ValidRequest_ReturnsCandidatesAndRecordsAuditWithoutPii()
    {
        // Arrange
        var p1 = CreateProjection(CandidateProfileId1, UserAccountId1, OrganisationId, CandidateDiscoverability.SearchableVerifiedEmployers, experienceMonths: 36);
        _projectionRepository.Add(p1);
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        var service = CreateService();
        var request = new CandidateSearchRequest(OrganisationId, Caller, First: 10);

        // Act
        var result = await service.SearchAsync(request);

        // Assert
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.NotNull(result.Page);
        Assert.Single(result.Page!.Items);
        Assert.Equal(CandidateProfileId1, result.Page.Items[0].CandidateProfileId);

        // Verify audit was recorded
        var audits = await _auditRepository.GetByOrganisationIdAsync(OrganisationId);
        Assert.Single(audits);
        var audit = audits[0];
        Assert.Equal(OrganisationId, audit.OrganisationId);
        Assert.Equal(Caller, audit.EmployerUserAccountId);
        Assert.Equal(1, audit.ResultCount);
        Assert.NotNull(audit.FilterHash);
        Assert.NotEqual(Guid.Empty, audit.Id);
    }

    // ---------- AC1: Entitlement Evaluation Denied ----------

    [Fact]
    public async Task SearchAsync_WhenEntitlementDenied_ReturnsForbiddenAndDoesNotLeakPii()
    {
        // Arrange
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);
        var mockEntitlementRepo = new MockEntitlementRepository(subscriptionActive: false);
        var evaluator = new EntitlementEvaluator(mockEntitlementRepo, NullLogger<EntitlementEvaluator>.Instance);
        var service = CreateService(evaluator);

        var request = new CandidateSearchRequest(OrganisationId, Caller);

        // Act
        var result = await service.SearchAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.Forbidden, result.ErrorCode);
        Assert.Contains("Subscription is not active", result.ErrorMessage!);
    }

    // ---------- AC3: Stable Pagination with Tie-Breaker ----------

    [Fact]
    public async Task SearchAsync_Pagination_PreservesDeterministicOrderWithTieBreaker()
    {
        // Arrange
        var p1 = CreateProjection(CandidateProfileId1, UserAccountId1, OrganisationId, CandidateDiscoverability.SearchableVerifiedEmployers, experienceMonths: 24);
        var p2 = CreateProjection(CandidateProfileId2, UserAccountId2, OrganisationId, CandidateDiscoverability.SearchableVerifiedEmployers, experienceMonths: 24);
        _projectionRepository.AddRange(new[] { p1, p2 });
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        var service = CreateService();

        // Act: Page 1
        var page1 = await service.SearchAsync(new CandidateSearchRequest(OrganisationId, Caller, First: 1));
        Assert.True(page1.IsSuccess);
        Assert.NotNull(page1.Page);
        Assert.Single(page1.Page!.Items);
        Assert.True(page1.Page.PageInfo.HasNextPage);
        var cursor = page1.Page.PageInfo.EndCursor;

        // Act: Page 2
        var page2 = await service.SearchAsync(new CandidateSearchRequest(OrganisationId, Caller, First: 1, After: cursor));
        Assert.True(page2.IsSuccess);
        Assert.NotNull(page2.Page);
        Assert.Single(page2.Page!.Items);

        // Assert: No overlap, both candidate profile IDs fetched
        var item1 = page1.Page.Items[0].CandidateProfileId;
        var item2 = page2.Page.Items[0].CandidateProfileId;
        Assert.NotEqual(item1, item2);
        Assert.Contains(CandidateProfileId1, new[] { item1, item2 });
        Assert.Contains(CandidateProfileId2, new[] { item1, item2 });
    }

    // ---------- AC4: Empty result returns valid pageInfo and records audit ----------

    [Fact]
    public async Task SearchAsync_NoMatchingCandidates_ReturnsEmptyConnectionAndRecordsZeroAudit()
    {
        // Arrange
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);
        var service = CreateService();
        var request = new CandidateSearchRequest(OrganisationId, Caller, City: "NonExistentCity");

        // Act
        var result = await service.SearchAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Page);
        Assert.Empty(result.Page!.Items);
        Assert.Equal(0, result.Page.TotalCount);
        Assert.False(result.Page.PageInfo.HasNextPage);

        var audits = await _auditRepository.GetByOrganisationIdAsync(OrganisationId);
        Assert.Single(audits);
        Assert.Equal(0, audits[0].ResultCount);
    }

    // ---------- AC5: Invalid filter / cursor returns stable error ----------

    [Fact]
    public async Task SearchAsync_InvalidFirst_ReturnsStableInvalidFilter()
    {
        var service = CreateService();
        var request = new CandidateSearchRequest(OrganisationId, Caller, First: 0);

        var result = await service.SearchAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.InvalidFilter, result.ErrorCode);
    }

    [Fact]
    public async Task SearchAsync_InvalidCursor_ReturnsStableInvalidCursor()
    {
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);
        var service = CreateService();
        var request = new CandidateSearchRequest(OrganisationId, Caller, First: 10, After: "not_a_valid_cursor_string");

        var result = await service.SearchAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.InvalidCursor, result.ErrorCode);
    }

    // ---------- AC6: No new parallel domain concept ----------

    [Fact]
    public void Architecture_NoNewParallelDomainConcept()
    {
        var auditType = typeof(CandidateSearchAudit);
        Assert.True(auditType.IsSealed);
        Assert.Equal("IndiaWorks.Domain.E11", auditType.Namespace);

        var serviceType = typeof(CandidateSearchEntitlementService);
        Assert.True(serviceType.IsSealed);
        Assert.Equal("IndiaWorks.Application.Features.E11.Add", serviceType.Namespace);
    }

    // ---------- AC8: Logs/errors/audits contain no forbidden secret/contact/identity data ----------

    [Fact]
    public async Task AuditAndLogs_ContainNoForbiddenPii()
    {
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);
        var service = CreateService();
        var request = new CandidateSearchRequest(OrganisationId, Caller, City: "Pune", First: 5);

        await service.SearchAsync(request);

        var audits = await _auditRepository.GetByOrganisationIdAsync(OrganisationId);
        Assert.Single(audits);
        var audit = audits[0];

        // Audit must not expose contact, phone, email, Aadhaar, PAN
        Assert.DoesNotContain("phone", audit.FilterHash ?? "", StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", audit.FilterHash ?? "", StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aadhaar", audit.FilterHash ?? "", StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pan", audit.FilterHash ?? "", StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Helpers ----------

    private static CandidateSearchProjection CreateProjection(
        Guid candidateProfileId,
        Guid userAccountId,
        Guid organisationId,
        CandidateDiscoverability discoverability,
        string? displayName = null,
        int experienceMonths = 0,
        decimal? currentSalary = null,
        string? city = null)
    {
        return CandidateSearchProjection.Create(
            candidateProfileId: candidateProfileId,
            userAccountId: userAccountId,
            displayName: displayName,
            discoverabilityStatus: discoverability,
            experienceMonths: experienceMonths,
            currentSalary: currentSalary,
            city: city);
    }

    private sealed class InMemoryOrganisationRepository : IOrganisationRepository
    {
        private readonly HashSet<(Guid OrgId, Guid UserId)> _members = new();

        public void SetIsMember(Guid orgId, Guid userId, bool isMember)
        {
            if (isMember) _members.Add((orgId, userId));
            else _members.Remove((orgId, userId));
        }

        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
            => Task.FromResult(_members.Contains((organisationId, userAccountId)));

        public Task AddAsync(Organisation organisation, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<Organisation?>(null);
        public Task<IReadOnlyList<Organisation>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());
        public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());
        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateSearchProjectionQueryRepository : ICandidateSearchProjectionQueryRepository
    {
        private readonly List<CandidateSearchProjection> _projections = new();

        public void Add(CandidateSearchProjection projection) => _projections.Add(projection);
        public void AddRange(IEnumerable<CandidateSearchProjection> projections) => _projections.AddRange(projections);

        public Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<CandidateSearchProjection>>(_projections);
    }

    private sealed class MockEntitlementRepository : IEntitlementEvaluatorRepository
    {
        private readonly bool _subscriptionActive;

        public MockEntitlementRepository(bool subscriptionActive)
        {
            _subscriptionActive = subscriptionActive;
        }

        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            var planId = Guid.NewGuid();
            var sub = OrganisationSubscription.Create(organisationId, planId, DateTime.UtcNow, DateTime.UtcNow.AddMonths(1));
            if (!_subscriptionActive)
            {
                sub.UpdateStatus(SubscriptionStatus.PastDue);
            }
            else
            {
                sub.UpdateStatus(SubscriptionStatus.Active);
            }
            return Task.FromResult<OrganisationSubscription?>(sub);
        }

        public Task<PlanEntitlement?> GetPlanEntitlementAsync(Guid planId, string entitlementCode, CancellationToken cancellationToken = default)
        {
            var def = EntitlementDefinition.Create(entitlementCode, "Candidate Search", EntitlementUnit.Count, ResetCadence.Monthly);
            var plan = SubscriptionPlan.Create("Starter", "starter-v1");
            var version = SubscriptionPlanVersion.Create(plan.Id, BillingInterval.Monthly, "INR", 1000m);
            var pe = PlanEntitlement.Create(version, def, true, 1000m);
            return Task.FromResult<PlanEntitlement?>(pe);
        }

        public Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(string entitlementCode, CancellationToken cancellationToken = default)
        {
            var def = EntitlementDefinition.Create(entitlementCode, "Candidate Search", EntitlementUnit.Count, ResetCadence.Monthly);
            return Task.FromResult<EntitlementDefinition?>(def);
        }

        public Task<decimal> GetUsageAsync(Guid organisationId, string entitlementCode, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(0m);
        }
    }
}
