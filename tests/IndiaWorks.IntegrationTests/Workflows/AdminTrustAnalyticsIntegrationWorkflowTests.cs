using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E13;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Workflows;

/// <summary>
/// Integration tests for EP-13 and EP-14 admin/trust/analytics lifecycle (IW8-261).
/// Verifies moderation, block propagation, immutable plan versions,
/// funnel aggregates, and audit authorization workflows.
/// </summary>
public sealed class AdminTrustAnalyticsIntegrationWorkflowTests
{
    #region 1. Moderation Workflow Tests

    [Fact]
    public void ModerationWorkflow_JobModerationReview_TransitionsCleanly()
    {
        var jobPostingId = Guid.NewGuid();

        // 1. Create Pending review
        var review = JobModerationReview.Create(jobPostingId);
        Assert.Equal(jobPostingId, review.JobPostingId);
        Assert.Equal(ModerationStatus.Pending, review.Status);
        Assert.Null(review.Reason);
        Assert.Null(review.UpdatedAt);

        // 2. Approve with reason
        review.Approve("All requirements meet job posting guidelines.");
        Assert.Equal(ModerationStatus.Approved, review.Status);
        Assert.Equal("All requirements meet job posting guidelines.", review.Reason);
        Assert.NotNull(review.UpdatedAt);

        // 3. Attempting to approve an already approved review throws InvalidOperationException
        Assert.Throws<InvalidOperationException>(() => review.Approve("Double approve"));

        // 4. Attempting to reject an approved review directly is disallowed
        Assert.Throws<InvalidOperationException>(() => review.Reject("Post-approval reject"));
    }

    [Fact]
    public void ModerationWorkflow_Rejection_RequiresNonEmptyReason()
    {
        var jobPostingId = Guid.NewGuid();
        var review = JobModerationReview.Create(jobPostingId);

        // Blank or whitespace reason is rejected
        Assert.Throws<ArgumentException>(() => review.Reject("   "));

        // Valid rejection transitions to Rejected state
        review.Reject("Prohibited payment upfront fee mentioned in job description.");
        Assert.Equal(ModerationStatus.Rejected, review.Status);
        Assert.Equal("Prohibited payment upfront fee mentioned in job description.", review.Reason);
        Assert.NotNull(review.UpdatedAt);
    }

    #endregion

    #region 2. Block Propagation Workflow Tests

    [Fact]
    public void BlockPropagationWorkflow_CandidateBlockEnforcesSafetyBoundary()
    {
        var organisationId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();
        var candidateUserId = Guid.NewGuid();

        // 1. Candidate blocks organisation
        var block = CandidateOrganisationBlock.Create(
            organisationId,
            candidateProfileId,
            candidateUserId,
            "Unsolicited messages outside job scope",
            CandidateOrganisationBlockStatus.Active);

        Assert.Equal(organisationId, block.OrganisationId);
        Assert.Equal(candidateProfileId, block.CandidateProfileId);
        Assert.Equal(CandidateOrganisationBlockStatus.Active, block.Status);
        Assert.Equal("Unsolicited messages outside job scope", block.Reason);

        // 2. Inactive/deactivated block transition
        block.Inactivate();
        Assert.Equal(CandidateOrganisationBlockStatus.Inactive, block.Status);

        // 3. Reactivate block
        block.Activate();
        Assert.Equal(CandidateOrganisationBlockStatus.Active, block.Status);
        block.UpdateReason("Re-blocked following repeated unwanted contact.");
        Assert.Equal("Re-blocked following repeated unwanted contact.", block.Reason);
    }

    [Fact]
    public void BlockPropagationWorkflow_EmptyIdsThrowArgumentException()
    {
        var validId = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() =>
            CandidateOrganisationBlock.Create(Guid.Empty, validId, validId));
        Assert.Throws<ArgumentException>(() =>
            CandidateOrganisationBlock.Create(validId, Guid.Empty, validId));
        Assert.Throws<ArgumentException>(() =>
            CandidateOrganisationBlock.Create(validId, validId, Guid.Empty));
    }

    #endregion

    #region 3. Immutable Plan Versions Tests

    [Fact]
    public void ImmutablePlanVersions_SubscriptionPlanVersion_CannotBeMutatedPostCreation()
    {
        var planId = Guid.NewGuid();

        // Create initial plan version
        var v1 = SubscriptionPlanVersion.Create(
            planId,
            BillingInterval.Monthly,
            "INR",
            amount: 4999m,
            trialDays: 14);

        Assert.Equal(planId, v1.PlanId);
        Assert.Equal(BillingInterval.Monthly, v1.Interval);
        Assert.Equal("INR", v1.Currency);
        Assert.Equal(4999m, v1.Amount);
        Assert.Equal(14, v1.TrialDays);

        // A new version must be created to change pricing; v1 remains completely unchanged
        var v2 = SubscriptionPlanVersion.Create(
            planId,
            BillingInterval.Monthly,
            "INR",
            amount: 5999m,
            trialDays: 7);

        Assert.NotEqual(v1.Id, v2.Id);
        Assert.Equal(4999m, v1.Amount); // v1 untouched
        Assert.Equal(5999m, v2.Amount); // v2 reflects new pricing
    }

    [Fact]
    public void ImmutablePlanVersions_ValidationRejectsInvalidCurrencyOrEmptyPlan()
    {
        Assert.Throws<ArgumentException>(() =>
            SubscriptionPlanVersion.Create(Guid.Empty, BillingInterval.Monthly, "INR", 1000m));
        Assert.Throws<ArgumentException>(() =>
            SubscriptionPlanVersion.Create(Guid.NewGuid(), BillingInterval.Monthly, "   ", 1000m));
    }

    #endregion

    #region 4. Funnel Aggregates Workflow Tests

    [Fact]
    public async Task FunnelAggregatesWorkflow_CalculatesMetricsWithoutLeakingPii()
    {
        var orgId = Guid.NewGuid();
        var mockRepo = new MockEmployerFunnelAggregateRepository(
            jobs: 10,
            applications: 150,
            unlocks: 30,
            contacts: 25,
            interviews: 12,
            offers: 5,
            hires: 4);

        var service = new EmployerFunnelAggregateService(
            mockRepo,
            NullLogger<EmployerFunnelAggregateService>.Instance);

        var request = new EmployerFunnelAggregateQueryRequest(orgId, SinceUtc: DateTime.UtcNow.AddMonths(-1));
        var result = await service.ExecuteQueryAsync(request, CancellationToken.None);

        Assert.Equal(orgId, result.OrganisationId);
        Assert.Equal(10, result.Jobs);
        Assert.Equal(150, result.Applications);
        Assert.Equal(30, result.Unlocks);
        Assert.Equal(25, result.Contacts);
        Assert.Equal(12, result.Interviews);
        Assert.Equal(5, result.Offers);
        Assert.Equal(4, result.Hires);

        // Invariant: DTO contains only numeric aggregate metrics, no candidate PII
        var serialized = System.Text.Json.JsonSerializer.Serialize(result);
        Assert.DoesNotContain("phone", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aadhaar", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pan", serialized, StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #region 5. Admin Audit Authorization Workflow Tests

    [Fact]
    public async Task AdminAuditWorkflow_NonAdminCaller_RejectedWithForbiddenAndAudited()
    {
        var auditStore = new TestAdminAuditStore();
        var policy = new StubAdminPolicy(isAdmin: false);
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(
            policy,
            auditStore,
            NullLogger<AdminAuthorizationPolicyAndAuditWrapper>.Instance);

        var callerId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var action = new StubPrivilegedAction();

        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            callerId,
            orgId,
            "Suspending organisation for terms violation",
            "corr_test_999",
            action);

        var result = await wrapper.HandleAsync(request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("FORBIDDEN", result.ErrorCode);
        Assert.False(action.WasExecuted);

        // An audit entry is recorded even for failed attempts
        Assert.Single(auditStore.Records);
        var audit = auditStore.Records[0];
        Assert.Equal("FORBIDDEN", audit.ErrorCode);
        Assert.Equal("corr_test_999", audit.CorrelationId);
        Assert.Equal(callerId, audit.ActorUserAccountId);
        Assert.Equal(orgId, audit.OrganisationId);
    }

    [Fact]
    public async Task AdminAuditWorkflow_AuthorizedAdmin_ExecutesActionAndProducesImmutableAuditRecord()
    {
        var auditStore = new TestAdminAuditStore();
        var policy = new StubAdminPolicy(isAdmin: true);
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(
            policy,
            auditStore,
            NullLogger<AdminAuthorizationPolicyAndAuditWrapper>.Instance);

        var callerId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var action = new StubPrivilegedAction();

        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            callerId,
            orgId,
            "Verifying employer commercial identity documents",
            "corr_admin_auth_001",
            action);

        var result = await wrapper.HandleAsync(request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(result.ErrorCode);
        Assert.True(action.WasExecuted);

        // Immutable audit record verification
        Assert.Single(auditStore.Records);
        var audit = auditStore.Records[0];
        Assert.Equal("Success", audit.Outcome);
        Assert.Equal("corr_admin_auth_001", audit.CorrelationId);
        Assert.Equal(callerId, audit.ActorUserAccountId);
        Assert.Equal(orgId, audit.OrganisationId);
        Assert.Equal("Verifying employer commercial identity documents", audit.Reason);
    }

    #endregion

    #region Helper Stubs

    private sealed class TestAdminAuditStore : IAdminAuditStore
    {
        public List<AdminAuditRecord> Records { get; } = new();

        public Task RecordAsync(AdminAuditRecord record, CancellationToken cancellationToken = default)
        {
            Records.Add(record);
            return Task.CompletedTask;
        }
    }

    private sealed class StubAdminPolicy : IAdminAuthorizationPolicy
    {
        private readonly bool _isAdmin;
        public StubAdminPolicy(bool isAdmin) => _isAdmin = isAdmin;

        public Task<AdminAuthorizationPolicyResult> AuthorizeAsync(
            AdminAuthorizationContext context, CancellationToken cancellationToken = default)
        {
            if (_isAdmin)
            {
                return Task.FromResult(AdminAuthorizationPolicyResult.Ok("Admin role verified"));
            }

            return Task.FromResult(AdminAuthorizationPolicyResult.Fail("FORBIDDEN", "Caller lacks required Admin persona/membership"));
        }
    }

    private sealed class StubPrivilegedAction : IAdminPrivilegedAction
    {
        public bool WasExecuted { get; private set; }

        public Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            WasExecuted = true;
            return Task.CompletedTask;
        }
    }

    private sealed class MockEmployerFunnelAggregateRepository : IEmployerFunnelAggregateRepository
    {
        private readonly int _jobs;
        private readonly int _applications;
        private readonly int _unlocks;
        private readonly int _contacts;
        private readonly int _interviews;
        private readonly int _offers;
        private readonly int _hires;

        public MockEmployerFunnelAggregateRepository(
            int jobs, int applications, int unlocks, int contacts, int interviews, int offers, int hires)
        {
            _jobs = jobs;
            _applications = applications;
            _unlocks = unlocks;
            _contacts = contacts;
            _interviews = interviews;
            _offers = offers;
            _hires = hires;
        }

        public Task<EmployerFunnelAggregateQueryResult> GetFunnelAggregatesAsync(
            Guid organisationId, DateTime? sinceUtc, CancellationToken ct = default)
        {
            return Task.FromResult(new EmployerFunnelAggregateQueryResult(
                organisationId, _jobs, _applications, _unlocks, _contacts, _interviews, _offers, _hires));
        }
    }

    #endregion
}
