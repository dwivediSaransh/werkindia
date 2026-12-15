using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E13;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E13;

public sealed class AddJobModerationReviewServiceTests
{
    private readonly InMemoryOrganisationRepository _orgRepo = new();
    private readonly InMemoryOrganisationMembershipRepository _membershipRepo = new();
    private readonly InMemoryJobPostingRepository _jobPostingRepo = new();
    private readonly InMemoryJobModerationReviewRepository _reviewRepo = new();
    private readonly AddJobModerationReviewService _service;

    public AddJobModerationReviewServiceTests()
    {
        _service = new AddJobModerationReviewService(
            _membershipRepo,
            _jobPostingRepo,
            _reviewRepo,
            NullLogger<AddJobModerationReviewService>.Instance);
    }

    [Fact]
    public async Task AddReviewAsync_HappyPath_CreatesReview()
    {
        // Arrange
        var moderatorOrgId = Guid.NewGuid();
        var ownerOrgId = Guid.NewGuid();
        var moderatorUser = Guid.NewGuid();

        var moderatorOrg = Organisation.Create("Moderator Corp Pvt Ltd", "Moderator Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var ownerOrg = Organisation.Create("Employer Corp Pvt Ltd", "Employer Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");

        await _orgRepo.AddAsync(moderatorOrg);
        await _orgRepo.AddAsync(ownerOrg);
        await _orgRepo.SaveChangesAsync();

        var membership = OrganisationMembership.Create(moderatorOrgId, moderatorUser, OrganisationRole.Admin);
        await _membershipRepo.AddAsync(membership);
        await _membershipRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(
            organisationId: ownerOrgId,
            title: "Software Engineer",
            description: "Develop backend systems.",
            EngagementMode.FullTime,
            vacancyCount: 2,
            Urgency.Normal,
            expiresAt: null);

        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        var request = new AddJobModerationReviewRequest(
            CallerUserAccountId: moderatorUser,
            ModeratorOrganisationId: moderatorOrgId,
            JobPostingId: jobPosting.Id,
            Status: ModerationStatus.Approved,
            Reason: "Job meets all requirements.");

        // Act
        var result = await _service.AddReviewAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.ReviewId);
        Assert.Equal(jobPosting.Id, result.JobPostingId);
        Assert.Equal(ModerationStatus.Approved, result.Status);

        var persistedReview = await _reviewRepo.GetByJobPostingIdAsync(jobPosting.Id);
        Assert.NotNull(persistedReview);
        Assert.Equal(ModerationStatus.Approved, persistedReview.Status);
        Assert.Equal("Job meets all requirements.", persistedReview.Reason);
    }

    [Fact]
    public async Task AddReviewAsync_SelfModeration_ReturnsSelfModerationNotAllowed()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        var user = Guid.NewGuid();

        var org = Organisation.Create("Own Corp Pvt Ltd", "Own Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        await _orgRepo.AddAsync(org);
        await _orgRepo.SaveChangesAsync();

        var membership = OrganisationMembership.Create(orgId, user, OrganisationRole.Admin);
        await _membershipRepo.AddAsync(membership);
        await _membershipRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(
            organisationId: orgId,
            title: "Software Engineer",
            description: "Develop backend systems.",
            EngagementMode.FullTime,
            vacancyCount: 2,
            Urgency.Normal,
            expiresAt: null);

        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        var request = new AddJobModerationReviewRequest(
            CallerUserAccountId: user,
            ModeratorOrganisationId: orgId,
            JobPostingId: jobPosting.Id,
            Status: ModerationStatus.Approved,
            Reason: "Self-approval attempt.");

        // Act
        var result = await _service.AddReviewAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(AddJobModerationReviewErrorCodes.SelfModerationNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task AddReviewAsync_DuplicateReview_ReturnsReviewAlreadyExists()
    {
        // Arrange
        var moderatorOrgId = Guid.NewGuid();
        var ownerOrgId = Guid.NewGuid();
        var moderatorUser = Guid.NewGuid();

        var moderatorOrg = Organisation.Create("Moderator Corp Pvt Ltd", "Moderator Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var ownerOrg = Organisation.Create("Employer Corp Pvt Ltd", "Employer Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");

        await _orgRepo.AddAsync(moderatorOrg);
        await _orgRepo.AddAsync(ownerOrg);
        await _orgRepo.SaveChangesAsync();

        var membership = OrganisationMembership.Create(moderatorOrgId, moderatorUser, OrganisationRole.Admin);
        await _membershipRepo.AddAsync(membership);
        await _membershipRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(
            organisationId: ownerOrgId,
            title: "Software Engineer",
            description: "Develop backend systems.",
            EngagementMode.FullTime,
            vacancyCount: 2,
            Urgency.Normal,
            expiresAt: null);

        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        // Create the first review
        var firstReview = JobModerationReview.Create(jobPosting.Id);
        firstReview.Approve("First review.");
        await _reviewRepo.AddAsync(firstReview);
        await _reviewRepo.SaveChangesAsync();

        var request = new AddJobModerationReviewRequest(
            CallerUserAccountId: moderatorUser,
            ModeratorOrganisationId: moderatorOrgId,
            JobPostingId: jobPosting.Id,
            Status: ModerationStatus.Rejected,
            Reason: "Second review attempt.");

        // Act
        var result = await _service.AddReviewAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(AddJobModerationReviewErrorCodes.ReviewAlreadyExists, result.ErrorCode);
    }

    [Fact]
    public async Task AddReviewAsync_EmptyReason_ReturnsReasonRequired()
    {
        // Arrange
        var moderatorOrgId = Guid.NewGuid();
        var ownerOrgId = Guid.NewGuid();
        var moderatorUser = Guid.NewGuid();

        var moderatorOrg = Organisation.Create("Moderator Corp Pvt Ltd", "Moderator Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var ownerOrg = Organisation.Create("Employer Corp Pvt Ltd", "Employer Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");

        await _orgRepo.AddAsync(moderatorOrg);
        await _orgRepo.AddAsync(ownerOrg);
        await _orgRepo.SaveChangesAsync();

        var membership = OrganisationMembership.Create(moderatorOrgId, moderatorUser, OrganisationRole.Admin);
        await _membershipRepo.AddAsync(membership);
        await _membershipRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(
            organisationId: ownerOrgId,
            title: "Software Engineer",
            description: "Develop backend systems.",
            EngagementMode.FullTime,
            vacancyCount: 2,
            Urgency.Normal,
            expiresAt: null);

        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        var request = new AddJobModerationReviewRequest(
            CallerUserAccountId: moderatorUser,
            ModeratorOrganisationId: moderatorOrgId,
            JobPostingId: jobPosting.Id,
            Status: ModerationStatus.Rejected,
            Reason: null);

        // Act
        var result = await _service.AddReviewAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(AddJobModerationReviewErrorCodes.ReasonRequired, result.ErrorCode);
    }

    // ----- In-memory repositories -----

    private sealed class InMemoryOrganisationRepository : IOrganisationRepository
    {
        private readonly Dictionary<Guid, Organisation> _orgs = new();
        public int SaveChangesCount { get; private set; }
        public IReadOnlyCollection<Organisation> Organisations => _orgs.Values.ToList();

        public Task AddAsync(Organisation org, CancellationToken ct = default) { _orgs[org.Id] = org; return Task.CompletedTask; }
        public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken ct = default) { _orgs.TryGetValue(id, out var o); return Task.FromResult(o); }
        public Task<IReadOnlyList<Organisation>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Organisation>>(ids.Where(_orgs.ContainsKey).Select(id => _orgs[id]).ToList());
        public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Organisation>>(_orgs.Values.ToList());
        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
        {
            // This repository doesn't have access to membership data, so we return false.
            // The tests that use this repository likely don't call this method, or if they do,
            // they expect a specific behavior. For now, we return false to satisfy the interface.
            return Task.FromResult(false);
        }
        public Task SaveChangesAsync(CancellationToken ct = default) { SaveChangesCount++; return Task.CompletedTask; }
    }

    private sealed class InMemoryOrganisationMembershipRepository : IOrganisationMembershipRepository
    {
        private readonly Dictionary<(Guid OrganisationId, Guid UserAccountId), OrganisationMembership> _memberships = new();
        public int SaveChangesCount { get; private set; }

        public Task AddAsync(OrganisationMembership membership, CancellationToken ct = default) 
        { 
            _memberships[(membership.OrganisationId, membership.UserAccountId)] = membership; 
            return Task.CompletedTask; 
        }
        public Task<OrganisationMembership?> GetAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default) 
            => Task.FromResult(_memberships.TryGetValue((organisationId, userAccountId), out var m) ? m : null);
        public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken ct = default) 
            => Task.FromResult<IReadOnlyList<OrganisationMembership>>(_memberships.Where(kvp => kvp.Key.UserAccountId == userAccountId).Select(kvp => kvp.Value).ToList());
        public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken ct = default) 
            => Task.FromResult<IReadOnlyList<OrganisationMembership>>(_memberships.Where(kvp => kvp.Key.OrganisationId == organisationId).Select(kvp => kvp.Value).ToList());
        public Task SaveChangesAsync(CancellationToken ct = default) { SaveChangesCount++; return Task.CompletedTask; }
    }

    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        private readonly Dictionary<Guid, JobPosting> _postings = new();
        public int SaveChangesCount { get; private set; }

        public Task AddAsync(JobPosting jp, CancellationToken ct = default) { _postings[jp.Id] = jp; return Task.CompletedTask; }
        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken ct = default) { _postings.TryGetValue(id, out var j); return Task.FromResult(j); }
        public Task SaveChangesAsync(CancellationToken ct = default) { SaveChangesCount++; return Task.CompletedTask; }
    }

    private sealed class InMemoryJobModerationReviewRepository : IJobModerationReviewRepository
    {
        private readonly Dictionary<Guid, JobModerationReview> _reviews = new();
        public int SaveChangesCount { get; private set; }

        public Task AddAsync(JobModerationReview r, CancellationToken ct = default) { _reviews[r.Id] = r; return Task.CompletedTask; }
        public Task<JobModerationReview?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken ct = default) => Task.FromResult(_reviews.Values.FirstOrDefault(r => r.JobPostingId == jobPostingId));
        public Task<IReadOnlyList<JobModerationReview>> GetPendingReviewsAsync(int first = 20, string? after = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobModerationReview>>(_reviews.Values.Where(r => r.Status == ModerationStatus.Pending).ToList());
        public Task SaveChangesAsync(CancellationToken ct = default) { SaveChangesCount++; return Task.CompletedTask; }
    }
}

public sealed class AbuseRateLimitPolicyTests
{
    private readonly InMemoryAbuseRateLimitStore _store = new();
    private readonly AbuseRateLimitPolicy _policy;

    public AbuseRateLimitPolicyTests()
    {
        _policy = new AbuseRateLimitPolicy(_store, NullLogger<AbuseRateLimitPolicy>.Instance);
    }

    [Fact]
    public async Task CheckAndIncrement_OtpSend_WithinLimit_Allowed()
    {
        var mobile = "+919876543210";
        for (int i = 1; i <= 5; i++)
        {
            var res = await _policy.CheckAndIncrementAsync(
                new RateLimitCheckRequest(AbuseRateLimitOperation.OtpSend, mobile));
            Assert.True(res.IsAllowed);
            Assert.Equal(i, res.CurrentCount);
        }

        // 6th attempt should be throttled
        var throttled = await _policy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(AbuseRateLimitOperation.OtpSend, mobile));
        Assert.False(throttled.IsAllowed);
        Assert.Equal(AbuseRateLimitErrorCodes.RateLimited, throttled.ErrorCode);
        Assert.True(throttled.RetryAfterSeconds > 0);
    }

    [Fact]
    public async Task CheckAndIncrement_OtpVerify_Exceeded_ReturnsOtpAttemptsExceeded()
    {
        var challengeId = Guid.NewGuid().ToString();
        for (int i = 1; i <= 5; i++)
        {
            var res = await _policy.CheckAndIncrementAsync(
                new RateLimitCheckRequest(AbuseRateLimitOperation.OtpVerify, challengeId));
            Assert.True(res.IsAllowed);
        }

        var throttled = await _policy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(AbuseRateLimitOperation.OtpVerify, challengeId));
        Assert.False(throttled.IsAllowed);
        Assert.Equal(AbuseRateLimitErrorCodes.OtpAttemptsExceeded, throttled.ErrorCode);
    }

    [Fact]
    public async Task CheckAndIncrement_JobApply_WithinLimit_Allowed()
    {
        var candidateId = Guid.NewGuid().ToString();
        var res = await _policy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(AbuseRateLimitOperation.JobApply, candidateId));
        Assert.True(res.IsAllowed);
        Assert.Equal(1, res.CurrentCount);
        Assert.Equal(30, res.Limit);
    }

    [Fact]
    public async Task CheckAndIncrement_ContactReveal_WithinLimit_Allowed()
    {
        var orgId = Guid.NewGuid().ToString();
        var res = await _policy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(AbuseRateLimitOperation.ContactReveal, orgId));
        Assert.True(res.IsAllowed);
        Assert.Equal(1, res.CurrentCount);
        Assert.Equal(50, res.Limit);
    }

    [Fact]
    public async Task CheckAndIncrement_MarketplaceReport_ThrottledWhenExceeded()
    {
        var userId = Guid.NewGuid().ToString();
        for (int i = 1; i <= 10; i++)
        {
            var res = await _policy.CheckAndIncrementAsync(
                new RateLimitCheckRequest(AbuseRateLimitOperation.MarketplaceReport, userId));
            Assert.True(res.IsAllowed);
        }

        var throttled = await _policy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(AbuseRateLimitOperation.MarketplaceReport, userId));
        Assert.False(throttled.IsAllowed);
        Assert.Equal(AbuseRateLimitErrorCodes.RateLimited, throttled.ErrorCode);
    }

    [Fact]
    public async Task CheckAndIncrement_CandidateUnlock_ThrottledWhenExceeded()
    {
        var orgId = Guid.NewGuid().ToString();
        for (int i = 1; i <= 20; i++)
        {
            var res = await _policy.CheckAndIncrementAsync(
                new RateLimitCheckRequest(AbuseRateLimitOperation.CandidateUnlock, orgId));
            Assert.True(res.IsAllowed);
        }

        var throttled = await _policy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(AbuseRateLimitOperation.CandidateUnlock, orgId));
        Assert.False(throttled.IsAllowed);
        Assert.Equal(AbuseRateLimitErrorCodes.RateLimited, throttled.ErrorCode);
    }

    [Fact]
    public async Task CheckAndIncrement_EmptyActorKey_ReturnsValidationFailed()
    {
        var res = await _policy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(AbuseRateLimitOperation.OtpSend, "   "));
        Assert.False(res.IsAllowed);
        Assert.Equal(AbuseRateLimitErrorCodes.ValidationFailed, res.ErrorCode);
    }

    [Fact]
    public async Task ResetCooldown_ClearsBucket_AllowsImmediateAction()
    {
        var mobile = "+919999988888";
        for (int i = 0; i < 5; i++)
        {
            await _policy.CheckAndIncrementAsync(
                new RateLimitCheckRequest(AbuseRateLimitOperation.OtpSend, mobile));
        }

        var throttled = await _policy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(AbuseRateLimitOperation.OtpSend, mobile));
        Assert.False(throttled.IsAllowed);

        // Reset cooldown
        await _policy.ResetCooldownAsync(AbuseRateLimitOperation.OtpSend, mobile);

        var allowed = await _policy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(AbuseRateLimitOperation.OtpSend, mobile));
        Assert.True(allowed.IsAllowed);
        Assert.Equal(1, allowed.CurrentCount);
    }
}