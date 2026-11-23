using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E10;

public sealed class ImplementTests
{
    private sealed class InMemoryJobApplicantsQueryRepository : IJobApplicantsQueryRepository
    {
        public readonly Dictionary<Guid, JobPosting> JobPostings = new();
        public readonly List<CandidateApplication> Applications = new();
        public readonly HashSet<(Guid OrgId, Guid CandidateId)> Unlocks = new();
        public readonly Dictionary<(Guid OrgId, Guid CandidateId), EmployerCandidateRelationship> Relationships = new();
        public readonly Dictionary<Guid, (string? Phone, string? Email)> UserContacts = new();

        public Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default)
        {
            JobPostings.TryGetValue(jobPostingId, out var job);
            return Task.FromResult(job);
        }

        public Task<int> CountApplicationsByJobAsync(
            Guid jobPostingId,
            string? status = null,
            string? stage = null,
            Guid? organisationId = null,
            CancellationToken ct = default)
        {
            var apps = Applications.Where(a => a.JobPostingId == jobPostingId);
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ApplicationStatus>(status, true, out var appStatus))
            {
                apps = apps.Where(a => a.Status == appStatus);
            }
            if (!string.IsNullOrWhiteSpace(stage) && organisationId.HasValue)
            {
                apps = apps.Where(a =>
                {
                    Relationships.TryGetValue((organisationId.Value, a.CandidateProfileId), out var rel);
                    var relStage = rel?.Stage ?? RelationshipStage.New;
                    return string.Equals(relStage, stage, StringComparison.OrdinalIgnoreCase);
                });
            }
            return Task.FromResult(apps.Count());
        }

        public Task<IReadOnlyList<CandidateApplication>> GetApplicationsByJobAsync(
            Guid jobPostingId,
            int skip,
            int take,
            string? status = null,
            string? stage = null,
            Guid? organisationId = null,
            CancellationToken ct = default)
        {
            var apps = Applications.Where(a => a.JobPostingId == jobPostingId);
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ApplicationStatus>(status, true, out var appStatus))
            {
                apps = apps.Where(a => a.Status == appStatus);
            }
            if (!string.IsNullOrWhiteSpace(stage) && organisationId.HasValue)
            {
                apps = apps.Where(a =>
                {
                    Relationships.TryGetValue((organisationId.Value, a.CandidateProfileId), out var rel);
                    var relStage = rel?.Stage ?? RelationshipStage.New;
                    return string.Equals(relStage, stage, StringComparison.OrdinalIgnoreCase);
                });
            }

            IReadOnlyList<CandidateApplication> list = apps
                .OrderByDescending(a => a.AppliedAt)
                .Skip(skip)
                .Take(take)
                .ToList();

            return Task.FromResult(list);
        }

        public Task<IReadOnlySet<Guid>> GetUnlockedCandidateIdsAsync(Guid organisationId, IEnumerable<Guid> candidateProfileIds, CancellationToken ct = default)
        {
            var set = new HashSet<Guid>();
            foreach (var cid in candidateProfileIds)
            {
                if (Unlocks.Contains((organisationId, cid)))
                {
                    set.Add(cid);
                }
            }
            return Task.FromResult<IReadOnlySet<Guid>>(set);
        }

        public Task<IReadOnlyDictionary<Guid, EmployerCandidateRelationship>> GetRelationshipsAsync(Guid organisationId, IEnumerable<Guid> candidateProfileIds, CancellationToken ct = default)
        {
            var dict = new Dictionary<Guid, EmployerCandidateRelationship>();
            foreach (var cid in candidateProfileIds)
            {
                if (Relationships.TryGetValue((organisationId, cid), out var rel))
                {
                    dict[cid] = rel;
                }
            }
            return Task.FromResult<IReadOnlyDictionary<Guid, EmployerCandidateRelationship>>(dict);
        }

        public Task<IReadOnlyDictionary<Guid, (string? Phone, string? Email)>> GetUserContactDetailsAsync(IEnumerable<Guid> userAccountIds, CancellationToken ct = default)
        {
            var dict = new Dictionary<Guid, (string? Phone, string? Email)>();
            foreach (var uid in userAccountIds)
            {
                if (UserContacts.TryGetValue(uid, out var contact))
                {
                    dict[uid] = contact;
                }
            }
            return Task.FromResult<IReadOnlyDictionary<Guid, (string? Phone, string? Email)>>(dict);
        }
    }

    private readonly InMemoryJobApplicantsQueryRepository _repo = new();
    private readonly JobApplicantsQueryService _service;

    public ImplementTests()
    {
        _service = new JobApplicantsQueryService(_repo, NullLogger<JobApplicantsQueryService>.Instance);
    }

    [Fact]
    public async Task QueryApplicants_EmptyOrganisationOrJob_ReturnsValidationFailed()
    {
        var result1 = await _service.QueryApplicantsAsync(new JobApplicantsQueryRequest(Guid.Empty, Guid.NewGuid()));
        Assert.False(result1.IsSuccess);
        Assert.Equal(JobApplicantsErrorCodes.ValidationFailed, result1.ErrorCode);

        var result2 = await _service.QueryApplicantsAsync(new JobApplicantsQueryRequest(Guid.NewGuid(), Guid.Empty));
        Assert.False(result2.IsSuccess);
        Assert.Equal(JobApplicantsErrorCodes.ValidationFailed, result2.ErrorCode);
    }

    [Fact]
    public async Task QueryApplicants_JobNotFound_ReturnsJobNotFound()
    {
        var orgId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var result = await _service.QueryApplicantsAsync(new JobApplicantsQueryRequest(orgId, jobId));

        Assert.False(result.IsSuccess);
        Assert.Equal(JobApplicantsErrorCodes.JobNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task QueryApplicants_JobBelongsToDifferentOrganisation_ReturnsForbidden()
    {
        var realOrgId = Guid.NewGuid();
        var attackerOrgId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var job = JobPosting.Create(realOrgId, "Warehouse Worker", "Operations", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _repo.JobPostings[jobId] = job;

        var result = await _service.QueryApplicantsAsync(new JobApplicantsQueryRequest(attackerOrgId, jobId));

        Assert.False(result.IsSuccess);
        Assert.Equal(JobApplicantsErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task QueryApplicants_CandidateNotUnlocked_MasksContactAndName()
    {
        var orgId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var job = JobPosting.Create(orgId, "Delivery Driver", "Logistics", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _repo.JobPostings[jobId] = job;

        var userAccountId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var candidate = CandidateProfile.Create(userAccountId, "Ramesh Kumar");
        typeof(CandidateProfile).GetProperty(nameof(CandidateProfile.Id))?.SetValue(candidate, candidateId);

        var app = CandidateApplication.Create(candidateId, jobId);
        typeof(CandidateApplication).GetProperty(nameof(CandidateApplication.CandidateProfile))?.SetValue(app, candidate);
        _repo.Applications.Add(app);

        // Act
        var result = await _service.QueryApplicantsAsync(new JobApplicantsQueryRequest(orgId, jobId));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Single(result.Items);
        var item = result.Items[0];
        Assert.Equal(app.Id, item.ApplicationId);
        Assert.False(item.Candidate.AlreadyUnlocked);
        Assert.Null(item.Candidate.ContactPhone);
        Assert.Null(item.Candidate.ContactEmail);
        Assert.StartsWith("Candidate ", item.Candidate.DisplayName);
        Assert.DoesNotContain("Ramesh", item.Candidate.DisplayName);
    }

    [Fact]
    public async Task QueryApplicants_CandidateUnlocked_RevealsContactAndDisplayName()
    {
        var orgId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var job = JobPosting.Create(orgId, "Store Manager", "Retail", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _repo.JobPostings[jobId] = job;

        var userAccountId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var candidate = CandidateProfile.Create(userAccountId, "Priya Sharma");
        typeof(CandidateProfile).GetProperty(nameof(CandidateProfile.Id))?.SetValue(candidate, candidateId);

        var app = CandidateApplication.Create(candidateId, jobId);
        typeof(CandidateApplication).GetProperty(nameof(CandidateApplication.CandidateProfile))?.SetValue(app, candidate);
        _repo.Applications.Add(app);

        // Mark unlocked and set user contacts
        _repo.Unlocks.Add((orgId, candidateId));
        _repo.UserContacts[userAccountId] = ("+919876543210", "priya@example.com");

        // Act
        var result = await _service.QueryApplicantsAsync(new JobApplicantsQueryRequest(orgId, jobId));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Single(result.Items);
        var item = result.Items[0];
        Assert.True(item.Candidate.AlreadyUnlocked);
        Assert.Equal("+919876543210", item.Candidate.ContactPhone);
        Assert.Equal("priya@example.com", item.Candidate.ContactEmail);
        Assert.Equal("Priya Sharma", item.Candidate.DisplayName);
    }

    [Fact]
    public async Task QueryApplicants_WithCRMRelationship_ReflectsStageNotesAndTags()
    {
        var orgId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var job = JobPosting.Create(orgId, "Security Guard", "Security", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _repo.JobPostings[jobId] = job;

        var userAccountId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var candidate = CandidateProfile.Create(userAccountId, "Amit Patel");
        typeof(CandidateProfile).GetProperty(nameof(CandidateProfile.Id))?.SetValue(candidate, candidateId);

        var app = CandidateApplication.Create(candidateId, jobId);
        typeof(CandidateApplication).GetProperty(nameof(CandidateApplication.CandidateProfile))?.SetValue(app, candidate);
        _repo.Applications.Add(app);

        // Setup CRM relationship
        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Interviewing);
        var authorId = Guid.NewGuid();
        rel.AddNote(authorId, "Candidate passed screening interview.");

        var tag = EmployerCandidateTag.Create(orgId, "Night Shift Ready");
        var tagAssignment = rel.AssignTag(tag.Id, authorId);
        typeof(EmployerCandidateTagAssignment).GetProperty(nameof(EmployerCandidateTagAssignment.Tag))?.SetValue(tagAssignment, tag);

        _repo.Relationships[(orgId, candidateId)] = rel;

        // Act
        var result = await _service.QueryApplicantsAsync(new JobApplicantsQueryRequest(orgId, jobId));

        // Assert
        Assert.True(result.IsSuccess);
        var item = result.Items[0];
        Assert.Equal("INTERVIEWING", item.Candidate.RelationshipStage);
        Assert.Equal(1, item.Candidate.NotesCount);
        Assert.Contains("Night Shift Ready", item.Candidate.Tags);
    }

    [Fact]
    public async Task QueryApplicants_Pagination_ReturnsCorrectSliceAndHasNextPage()
    {
        var orgId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var job = JobPosting.Create(orgId, "Electrician", "Facilities", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _repo.JobPostings[jobId] = job;

        for (int i = 0; i < 3; i++)
        {
            var cid = Guid.NewGuid();
            var app = CandidateApplication.Create(cid, jobId);
            _repo.Applications.Add(app);
        }

        var result = await _service.QueryApplicantsAsync(new JobApplicantsQueryRequest(orgId, jobId, First: 2, Skip: 0));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(3, result.TotalCount);
        Assert.True(result.HasNextPage);
        Assert.NotNull(result.EndCursor);
    }

    [Fact]
    public async Task QueryApplicants_FilterByStatusAndStage_ReturnsFilteredResults()
    {
        var orgId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var job = JobPosting.Create(orgId, "Driver", "Logistics", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _repo.JobPostings[jobId] = job;

        var cid1 = Guid.NewGuid();
        var app1 = CandidateApplication.Create(cid1, jobId);
        app1.UpdateStatus(ApplicationStatus.Shortlisted);
        _repo.Applications.Add(app1);

        var cid2 = Guid.NewGuid();
        var app2 = CandidateApplication.Create(cid2, jobId);
        app2.UpdateStatus(ApplicationStatus.Applied);
        _repo.Applications.Add(app2);

        var rel1 = EmployerCandidateRelationship.Create(orgId, cid1, RelationshipStage.Interviewing);
        _repo.Relationships[(orgId, cid1)] = rel1;

        // Query with status filter
        var statusFiltered = await _service.QueryApplicantsAsync(
            new JobApplicantsQueryRequest(orgId, jobId, Status: "Shortlisted"));
        Assert.True(statusFiltered.IsSuccess);
        Assert.Single(statusFiltered.Items);
        Assert.Equal("Shortlisted", statusFiltered.Items[0].Status);

        // Query with stage filter
        var stageFiltered = await _service.QueryApplicantsAsync(
            new JobApplicantsQueryRequest(orgId, jobId, Stage: "Interviewing"));
        Assert.True(stageFiltered.IsSuccess);
        Assert.Single(stageFiltered.Items);
        Assert.Equal("INTERVIEWING", stageFiltered.Items[0].Candidate.RelationshipStage);
    }
}

public sealed class RecruitingRelationshipStageServiceTests
{
    private sealed class InMemoryRecruitingRelationshipStageRepository : IRecruitingRelationshipStageRepository
    {
        public readonly Dictionary<(Guid OrgId, Guid CandidateId), EmployerCandidateRelationship> Relationships = new();
        public readonly HashSet<Guid> ExistingCandidates = new();
        public readonly Dictionary<Guid, JobPosting> JobPostings = new();
        public readonly HashSet<(Guid OrgId, Guid UserId)> Memberships = new();

        public Task<EmployerCandidateRelationship?> GetRelationshipAsync(Guid organisationId, Guid candidateProfileId, CancellationToken ct = default)
        {
            Relationships.TryGetValue((organisationId, candidateProfileId), out var rel);
            return Task.FromResult(rel);
        }

        public Task<bool> CandidateExistsAsync(Guid candidateProfileId, CancellationToken ct = default)
        {
            return Task.FromResult(ExistingCandidates.Contains(candidateProfileId));
        }

        public Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default)
        {
            JobPostings.TryGetValue(jobPostingId, out var job);
            return Task.FromResult(job);
        }

        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
        {
            return Task.FromResult(Memberships.Contains((organisationId, userAccountId)));
        }

        public Task SaveRelationshipAsync(EmployerCandidateRelationship relationship, bool isNew, CancellationToken ct = default)
        {
            Relationships[(relationship.OrganisationId, relationship.CandidateProfileId)] = relationship;
            return Task.CompletedTask;
        }
    }

    private readonly InMemoryRecruitingRelationshipStageRepository _repo = new();
    private readonly RecruitingRelationshipStageService _service;

    public RecruitingRelationshipStageServiceTests()
    {
        _service = new RecruitingRelationshipStageService(_repo, NullLogger<RecruitingRelationshipStageService>.Instance);
    }

    [Fact]
    public async Task UpsertStage_EmptyOrganisationOrCandidate_ReturnsValidationFailed()
    {
        var result1 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(Guid.Empty, Guid.NewGuid(), RelationshipStage.New));
        Assert.False(result1.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.ValidationFailed, result1.ErrorCode);

        var result2 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(Guid.NewGuid(), Guid.Empty, RelationshipStage.New));
        Assert.False(result2.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.ValidationFailed, result2.ErrorCode);

        var result3 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(Guid.NewGuid(), Guid.NewGuid(), "   "));
        Assert.False(result3.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.ValidationFailed, result3.ErrorCode);
    }

    [Fact]
    public async Task UpsertStage_InvalidStageOrSource_ReturnsValidationFailed()
    {
        var resultStage = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(Guid.NewGuid(), Guid.NewGuid(), "NONEXISTENT_STAGE"));
        Assert.False(resultStage.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.ValidationFailed, resultStage.ErrorCode);

        var resultSource = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(Guid.NewGuid(), Guid.NewGuid(), RelationshipStage.New, Source: "INVALID_SRC"));
        Assert.False(resultSource.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.ValidationFailed, resultSource.ErrorCode);
    }

    [Fact]
    public async Task UpsertStage_CallerNotMember_ReturnsForbidden()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var callerUserId = Guid.NewGuid();

        var result = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.New, CallerUserId: callerUserId));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task UpsertStage_CandidateNotFound_ReturnsNotFound()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();

        var result = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.New));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task UpsertStage_JobNotFound_ReturnsNotFound()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        _repo.ExistingCandidates.Add(candidateId);

        var result = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.New, JobPostingId: jobId));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task UpsertStage_JobBelongsToDifferentOrganisation_ReturnsForbidden()
    {
        var orgId = Guid.NewGuid();
        var otherOrgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        _repo.ExistingCandidates.Add(candidateId);
        var job = JobPosting.Create(otherOrgId, "Fitter", "Manufacturing", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _repo.JobPostings[jobId] = job;

        var result = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.New, JobPostingId: jobId));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task UpsertStage_NewRelationship_InvalidInitialStageHired_ReturnsInvalidStageTransition()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        _repo.ExistingCandidates.Add(candidateId);

        // Attempting to create a brand new relationship directly in HIRED or OFFERED stage is forbidden
        var resultHired = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Hired));
        Assert.False(resultHired.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.InvalidStageTransition, resultHired.ErrorCode);

        var resultOffered = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Offered));
        Assert.False(resultOffered.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.InvalidStageTransition, resultOffered.ErrorCode);
    }

    [Fact]
    public async Task UpsertStage_NewRelationship_ValidInitialStages_CreatesRelationshipAndLinksJob()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var callerUserId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        _repo.ExistingCandidates.Add(candidateId);
        _repo.Memberships.Add((orgId, callerUserId));

        var job = JobPosting.Create(orgId, "Machinist", "Manufacturing", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        _repo.JobPostings[jobId] = job;

        var result = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(
                orgId,
                candidateId,
                RelationshipStage.New,
                Source: RelationshipSource.Search,
                JobPostingId: jobId,
                OwnerUserAccountId: ownerId,
                CallerUserId: callerUserId));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Relationship);
        Assert.Equal(orgId, result.Relationship.OrganisationId);
        Assert.Equal(candidateId, result.Relationship.CandidateProfileId);
        Assert.Equal(RelationshipStage.New, result.Relationship.Stage);
        Assert.Equal(RelationshipSource.Search, result.Relationship.Source);
        Assert.Equal(ownerId, result.Relationship.OwnerUserAccountId);
        Assert.Contains(jobId, result.Relationship.LinkedJobIds);
        Assert.False(result.Relationship.IsBlocked);
        Assert.False(result.Relationship.DoNotContact);
    }

    [Fact]
    public async Task UpsertStage_ExistingRelationship_BlockedCandidate_ReturnsCandidateBlocked()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        _repo.ExistingCandidates.Add(candidateId);

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.New);
        rel.Block();
        _repo.Relationships[(orgId, candidateId)] = rel;

        var result = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Contacted));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.CandidateBlocked, result.ErrorCode);
    }

    [Fact]
    public async Task UpsertStage_ExistingRelationship_InvalidTransitionNewToHired_ReturnsInvalidStageTransition()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        _repo.ExistingCandidates.Add(candidateId);

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.New);
        _repo.Relationships[(orgId, candidateId)] = rel;

        // NEW -> HIRED is forbidden
        var result = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Hired));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.InvalidStageTransition, result.ErrorCode);
    }

    [Fact]
    public async Task UpsertStage_ExistingRelationship_FullLifecycleProgression_Succeeds()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        _repo.ExistingCandidates.Add(candidateId);

        // 1. Create at NEW
        var step1 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.New));
        Assert.True(step1.IsSuccess);
        Assert.Equal(RelationshipStage.New, step1.Relationship!.Stage);

        // 2. NEW -> CONTACTED
        var step2 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Contacted));
        Assert.True(step2.IsSuccess);
        Assert.Equal(RelationshipStage.Contacted, step2.Relationship!.Stage);

        // 3. CONTACTED -> SCREENING
        var step3 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Screening));
        Assert.True(step3.IsSuccess);
        Assert.Equal(RelationshipStage.Screening, step3.Relationship!.Stage);

        // 4. SCREENING -> INTERVIEWING
        var step4 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Interviewing));
        Assert.True(step4.IsSuccess);
        Assert.Equal(RelationshipStage.Interviewing, step4.Relationship!.Stage);

        // 5. INTERVIEWING -> OFFERED
        var step5 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Offered));
        Assert.True(step5.IsSuccess);
        Assert.Equal(RelationshipStage.Offered, step5.Relationship!.Stage);

        // 6. OFFERED -> HIRED
        var step6 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Hired));
        Assert.True(step6.IsSuccess);
        Assert.Equal(RelationshipStage.Hired, step6.Relationship!.Stage);

        // 7. HIRED -> ARCHIVED
        var step7 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Archived));
        Assert.True(step7.IsSuccess);
        Assert.Equal(RelationshipStage.Archived, step7.Relationship!.Stage);

        // 8. Re-open ARCHIVED -> SCREENING for a new opportunity
        var step8 = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Screening));
        Assert.True(step8.IsSuccess);
        Assert.Equal(RelationshipStage.Screening, step8.Relationship!.Stage);
    }

    [Fact]
    public async Task UpsertStage_ExistingRelationship_ReopenFromRejected_Succeeds()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        _repo.ExistingCandidates.Add(candidateId);

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening);
        rel.UpdateStage(RelationshipStage.Rejected);
        _repo.Relationships[(orgId, candidateId)] = rel;

        // Reopen REJECTED -> CONTACTED
        var result = await _service.UpsertStageAsync(
            new RecruitingRelationshipStageRequest(orgId, candidateId, RelationshipStage.Contacted));

        Assert.True(result.IsSuccess);
        Assert.Equal(RelationshipStage.Contacted, result.Relationship!.Stage);
    }

    [Fact]
    public async Task GetRelationship_ExistingAndNotFound_HandledCorrectly()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var callerUserId = Guid.NewGuid();
        _repo.Memberships.Add((orgId, callerUserId));

        // Not found
        var notFound = await _service.GetRelationshipAsync(orgId, candidateId, callerUserId);
        Assert.False(notFound.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.NotFound, notFound.ErrorCode);

        // Add relationship
        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Interviewing);
        _repo.Relationships[(orgId, candidateId)] = rel;

        // Get relationship
        var found = await _service.GetRelationshipAsync(orgId, candidateId, callerUserId);
        Assert.True(found.IsSuccess);
        Assert.Equal(RelationshipStage.Interviewing, found.Relationship!.Stage);

        // Forbidden caller
        var unauthorizedCaller = Guid.NewGuid();
        var forbidden = await _service.GetRelationshipAsync(orgId, candidateId, unauthorizedCaller);
        Assert.False(forbidden.IsSuccess);
        Assert.Equal(RecruitingRelationshipErrorCodes.Forbidden, forbidden.ErrorCode);
    }
}

public sealed class RecruiterOwnerAssignmentServiceTests
{
    private sealed class InMemoryRecruiterOwnerAssignmentRepository : IRecruiterOwnerAssignmentRepository
    {
        public readonly Dictionary<(Guid OrgId, Guid CandidateId), EmployerCandidateRelationship> Relationships = new();
        public readonly Dictionary<(Guid OrgId, Guid UserId), OrganisationMembership> Memberships = new();

        public Task<EmployerCandidateRelationship?> GetRelationshipAsync(Guid organisationId, Guid candidateProfileId, CancellationToken ct = default)
        {
            Relationships.TryGetValue((organisationId, candidateProfileId), out var rel);
            return Task.FromResult(rel);
        }

        public Task<OrganisationMembership?> GetMembershipAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
        {
            Memberships.TryGetValue((organisationId, userAccountId), out var m);
            return Task.FromResult(m);
        }

        public Task<IReadOnlyList<EmployerCandidateRelationship>> GetRelationshipsByOwnerAsync(Guid organisationId, Guid ownerUserAccountId, CancellationToken ct = default)
        {
            IReadOnlyList<EmployerCandidateRelationship> list = Relationships.Values
                .Where(r => r.OrganisationId == organisationId && r.OwnerUserAccountId == ownerUserAccountId)
                .ToList();
            return Task.FromResult(list);
        }

        public Task SaveRelationshipAsync(EmployerCandidateRelationship relationship, CancellationToken ct = default)
        {
            Relationships[(relationship.OrganisationId, relationship.CandidateProfileId)] = relationship;
            return Task.CompletedTask;
        }

        public Task SaveRelationshipsAsync(IEnumerable<EmployerCandidateRelationship> relationships, CancellationToken ct = default)
        {
            foreach (var r in relationships)
            {
                Relationships[(r.OrganisationId, r.CandidateProfileId)] = r;
            }
            return Task.CompletedTask;
        }
    }

    private readonly InMemoryRecruiterOwnerAssignmentRepository _repo = new();
    private readonly RecruiterOwnerAssignmentService _service;

    public RecruiterOwnerAssignmentServiceTests()
    {
        _service = new RecruiterOwnerAssignmentService(_repo, NullLogger<RecruiterOwnerAssignmentService>.Instance);
    }

    [Fact]
    public async Task AssignOwner_ValidationFailures_ReturnsValidationFailed()
    {
        var result1 = await _service.AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(Guid.Empty, Guid.NewGuid(), Guid.NewGuid()));
        Assert.False(result1.IsSuccess);
        Assert.Equal(RecruiterOwnerErrorCodes.ValidationFailed, result1.ErrorCode);

        var result2 = await _service.AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(Guid.NewGuid(), Guid.Empty, Guid.NewGuid()));
        Assert.False(result2.IsSuccess);
        Assert.Equal(RecruiterOwnerErrorCodes.ValidationFailed, result2.ErrorCode);
    }

    [Fact]
    public async Task AssignOwner_CallerLacksPermission_ReturnsForbidden()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var callerId = Guid.NewGuid();

        // Caller is a Viewer (cannot manage jobs)
        var viewerMembership = OrganisationMembership.Create(orgId, callerId, IndiaWorks.Domain.E02.OrganisationRole.Viewer);
        _repo.Memberships[(orgId, callerId)] = viewerMembership;

        var result = await _service.AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(orgId, candidateId, Guid.NewGuid(), CallerUserId: callerId));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruiterOwnerErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task AssignOwner_TargetOwnerNotFound_ReturnsNotFound()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var nonMemberId = Guid.NewGuid();

        var result = await _service.AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(orgId, candidateId, nonMemberId));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruiterOwnerErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task AssignOwner_TargetOwnerInactive_ReturnsMembershipInactive()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var recruiterId = Guid.NewGuid();

        var suspendedMembership = OrganisationMembership.Create(orgId, recruiterId, IndiaWorks.Domain.E02.OrganisationRole.Recruiter);
        suspendedMembership.Suspend();
        _repo.Memberships[(orgId, recruiterId)] = suspendedMembership;

        var result = await _service.AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(orgId, candidateId, recruiterId));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruiterOwnerErrorCodes.MembershipInactive, result.ErrorCode);
    }

    [Fact]
    public async Task AssignOwner_TargetOwnerRoleViewer_ReturnsRoleNotAllowed()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();

        var viewerMembership = OrganisationMembership.Create(orgId, viewerId, IndiaWorks.Domain.E02.OrganisationRole.Viewer);
        _repo.Memberships[(orgId, viewerId)] = viewerMembership;

        var result = await _service.AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(orgId, candidateId, viewerId));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruiterOwnerErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task AssignOwner_RelationshipNotFound_ReturnsNotFound()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var recruiterId = Guid.NewGuid();

        var recruiterMembership = OrganisationMembership.Create(orgId, recruiterId, IndiaWorks.Domain.E02.OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, recruiterId)] = recruiterMembership;

        var result = await _service.AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(orgId, candidateId, recruiterId));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruiterOwnerErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task AssignOwner_RelationshipBlocked_ReturnsCandidateBlocked()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var recruiterId = Guid.NewGuid();

        var recruiterMembership = OrganisationMembership.Create(orgId, recruiterId, IndiaWorks.Domain.E02.OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, recruiterId)] = recruiterMembership;

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.New);
        rel.Block();
        _repo.Relationships[(orgId, candidateId)] = rel;

        var result = await _service.AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(orgId, candidateId, recruiterId));

        Assert.False(result.IsSuccess);
        Assert.Equal(RecruiterOwnerErrorCodes.CandidateBlocked, result.ErrorCode);
    }

    [Fact]
    public async Task AssignOwner_ValidActiveRecruiter_AssignsOwnerAndRecordsInteraction()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var recruiterId = Guid.NewGuid();
        var callerId = Guid.NewGuid();

        var callerMembership = OrganisationMembership.Create(orgId, callerId, IndiaWorks.Domain.E02.OrganisationRole.Admin);
        _repo.Memberships[(orgId, callerId)] = callerMembership;

        var recruiterMembership = OrganisationMembership.Create(orgId, recruiterId, IndiaWorks.Domain.E02.OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, recruiterId)] = recruiterMembership;

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening);
        _repo.Relationships[(orgId, candidateId)] = rel;

        var result = await _service.AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(orgId, candidateId, recruiterId, CallerUserId: callerId));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Relationship);
        Assert.Equal(recruiterId, result.Relationship.OwnerUserAccountId);
        Assert.Equal(recruiterId, rel.OwnerUserAccountId);
    }

    [Fact]
    public async Task ClearOwner_SetsOwnerToNull()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var recruiterId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening);
        rel.AssignOwner(recruiterId);
        _repo.Relationships[(orgId, candidateId)] = rel;

        var result = await _service.ClearOwnerAsync(orgId, candidateId);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Relationship!.OwnerUserAccountId);
        Assert.Null(rel.OwnerUserAccountId);
    }

    [Fact]
    public async Task ReassignRemovedMemberRelationships_WithReplacement_ReassignsAllCandidates()
    {
        var orgId = Guid.NewGuid();
        var removedRecruiterId = Guid.NewGuid();
        var newRecruiterId = Guid.NewGuid();
        var adminCallerId = Guid.NewGuid();

        var adminMembership = OrganisationMembership.Create(orgId, adminCallerId, IndiaWorks.Domain.E02.OrganisationRole.Admin);
        _repo.Memberships[(orgId, adminCallerId)] = adminMembership;

        var newRecruiterMembership = OrganisationMembership.Create(orgId, newRecruiterId, IndiaWorks.Domain.E02.OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, newRecruiterId)] = newRecruiterMembership;

        // Create 3 candidate relationships owned by removed recruiter
        for (int i = 0; i < 3; i++)
        {
            var cid = Guid.NewGuid();
            var rel = EmployerCandidateRelationship.Create(orgId, cid, RelationshipStage.Interviewing);
            rel.AssignOwner(removedRecruiterId);
            _repo.Relationships[(orgId, cid)] = rel;
        }

        var result = await _service.ReassignOrClearMemberRelationshipsAsync(
            new ReassignRemovedMemberRelationshipsRequest(
                orgId,
                removedRecruiterId,
                ReplacementUserAccountId: newRecruiterId,
                CallerUserId: adminCallerId));

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.AffectedCount);
        Assert.Equal(newRecruiterId, result.NewOwnerUserAccountId);

        // Verify all 3 now have new recruiter
        Assert.All(_repo.Relationships.Values, r => Assert.Equal(newRecruiterId, r.OwnerUserAccountId));
    }

    [Fact]
    public async Task ReassignRemovedMemberRelationships_WithNullReplacement_ClearsAllSafely()
    {
        var orgId = Guid.NewGuid();
        var removedRecruiterId = Guid.NewGuid();

        for (int i = 0; i < 2; i++)
        {
            var cid = Guid.NewGuid();
            var rel = EmployerCandidateRelationship.Create(orgId, cid, RelationshipStage.Screening);
            rel.AssignOwner(removedRecruiterId);
            _repo.Relationships[(orgId, cid)] = rel;
        }

        var result = await _service.ReassignOrClearMemberRelationshipsAsync(
            new ReassignRemovedMemberRelationshipsRequest(orgId, removedRecruiterId));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.AffectedCount);
        Assert.Null(result.NewOwnerUserAccountId);

        // Verify all are cleared
        Assert.All(_repo.Relationships.Values, r => Assert.Null(r.OwnerUserAccountId));
    }
}

public sealed class EmployerCandidateNotesServiceTests
{
    private sealed class InMemoryEmployerCandidateNotesRepository : IEmployerCandidateNotesRepository
    {
        public readonly Dictionary<Guid, EmployerCandidateRelationship> Relationships = new();
        public readonly Dictionary<(Guid OrgId, Guid CandidateId), EmployerCandidateRelationship> RelationshipsByPair = new();
        public readonly Dictionary<(Guid OrgId, Guid UserId), OrganisationMembership> Memberships = new();
        public readonly List<EmployerCandidateNote> Notes = new();

        public Task<EmployerCandidateRelationship?> GetRelationshipByIdAsync(Guid relationshipId, CancellationToken ct = default)
        {
            Relationships.TryGetValue(relationshipId, out var rel);
            return Task.FromResult(rel);
        }

        public Task<EmployerCandidateRelationship?> GetRelationshipAsync(Guid organisationId, Guid candidateProfileId, CancellationToken ct = default)
        {
            RelationshipsByPair.TryGetValue((organisationId, candidateProfileId), out var rel);
            return Task.FromResult(rel);
        }

        public Task<OrganisationMembership?> GetMembershipAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
        {
            Memberships.TryGetValue((organisationId, userAccountId), out var m);
            return Task.FromResult(m);
        }

        public Task<IReadOnlyList<EmployerCandidateNote>> GetNotesAsync(Guid relationshipId, CancellationToken ct = default)
        {
            IReadOnlyList<EmployerCandidateNote> list = Notes
                .Where(n => n.EmployerCandidateRelationshipId == relationshipId)
                .ToList();
            return Task.FromResult(list);
        }

        public Task SaveNoteAsync(EmployerCandidateRelationship relationship, EmployerCandidateNote note, CancellationToken ct = default)
        {
            Notes.Add(note);
            Relationships[relationship.Id] = relationship;
            RelationshipsByPair[(relationship.OrganisationId, relationship.CandidateProfileId)] = relationship;
            return Task.CompletedTask;
        }
    }

    private readonly InMemoryEmployerCandidateNotesRepository _repo = new();
    private readonly EmployerCandidateNotesService _service;

    public EmployerCandidateNotesServiceTests()
    {
        _service = new EmployerCandidateNotesService(_repo, NullLogger<EmployerCandidateNotesService>.Instance);
    }

    [Fact]
    public async Task CreateNote_ValidationFailures_ReturnsValidationFailed()
    {
        // Empty note
        var r1 = await _service.CreateNoteAsync(
            new CreateEmployerCandidateNoteRequest(Guid.NewGuid(), Guid.NewGuid(), "   "));
        Assert.False(r1.IsSuccess);
        Assert.Equal(EmployerCandidateNotesErrorCodes.ValidationFailed, r1.ErrorCode);

        // Note exceeding max length (2000 chars)
        var longNote = new string('A', EmployerCandidateNote.MaxNoteLength + 1);
        var r2 = await _service.CreateNoteAsync(
            new CreateEmployerCandidateNoteRequest(Guid.NewGuid(), Guid.NewGuid(), longNote));
        Assert.False(r2.IsSuccess);
        Assert.Equal(EmployerCandidateNotesErrorCodes.ValidationFailed, r2.ErrorCode);

        // Empty author user account id
        var r3 = await _service.CreateNoteAsync(
            new CreateEmployerCandidateNoteRequest(Guid.NewGuid(), Guid.Empty, "Good candidate."));
        Assert.False(r3.IsSuccess);
        Assert.Equal(EmployerCandidateNotesErrorCodes.ValidationFailed, r3.ErrorCode);
    }

    [Fact]
    public async Task CreateNote_RelationshipNotFound_ReturnsRelationshipNotFound()
    {
        var r = await _service.CreateNoteAsync(
            new CreateEmployerCandidateNoteRequest(Guid.NewGuid(), Guid.NewGuid(), "Great performance in interview."));
        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateNotesErrorCodes.RelationshipNotFound, r.ErrorCode);
    }

    [Fact]
    public async Task CreateNote_RelationshipBlocked_ReturnsCandidateBlocked()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var authorId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening);
        rel.Block();
        _repo.Relationships[rel.Id] = rel;
        _repo.RelationshipsByPair[(orgId, candidateId)] = rel;

        var r = await _service.CreateNoteAsync(
            new CreateEmployerCandidateNoteRequest(rel.Id, authorId, "Candidate profile blocked."));
        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateNotesErrorCodes.CandidateBlocked, r.ErrorCode);
    }

    [Fact]
    public async Task CreateNote_AuthorLacksRecruiterPermissions_ReturnsForbidden()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var authorId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Interviewing);
        _repo.Relationships[rel.Id] = rel;
        _repo.RelationshipsByPair[(orgId, candidateId)] = rel;

        // Author is Viewer (cannot manage jobs/pipeline)
        var viewerMembership = OrganisationMembership.Create(orgId, authorId, OrganisationRole.Viewer);
        _repo.Memberships[(orgId, authorId)] = viewerMembership;

        var r = await _service.CreateNoteAsync(
            new CreateEmployerCandidateNoteRequest(rel.Id, authorId, "Observations from initial screen."));
        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateNotesErrorCodes.Forbidden, r.ErrorCode);
    }

    [Fact]
    public async Task CreateNote_AuthorValidRecruiter_CreatesImmutableNoteAndRecordsInteraction()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var authorId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Interviewing);
        _repo.Relationships[rel.Id] = rel;
        _repo.RelationshipsByPair[(orgId, candidateId)] = rel;

        var recruiterMembership = OrganisationMembership.Create(orgId, authorId, OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, authorId)] = recruiterMembership;

        var r = await _service.CreateNoteAsync(
            new CreateEmployerCandidateNoteRequest(rel.Id, authorId, "Candidate cleared technical assessment with 85% score."));

        Assert.True(r.IsSuccess);
        Assert.NotNull(r.Note);
        Assert.Equal(rel.Id, r.Note.RelationshipId);
        Assert.Equal(authorId, r.Note.AuthorUserAccountId);
        Assert.Equal("Candidate cleared technical assessment with 85% score.", r.Note.Note);
        Assert.Single(_repo.Notes);
    }

    [Fact]
    public async Task ListNotes_CallerLacksPermission_ReturnsForbidden()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var candidateUserId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Interviewing);
        _repo.Relationships[rel.Id] = rel;

        // Candidate user is not a member of organisation
        var r = await _service.ListNotesAsync(
            new ListEmployerCandidateNotesRequest(rel.Id, candidateUserId));

        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateNotesErrorCodes.Forbidden, r.ErrorCode);
    }

    [Fact]
    public async Task ListNotes_ValidRecruiter_ReturnsNotesOrdered()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var recruiterId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Interviewing);
        _repo.Relationships[rel.Id] = rel;

        var recruiterMembership = OrganisationMembership.Create(orgId, recruiterId, OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, recruiterId)] = recruiterMembership;

        // Seed 2 notes
        var note1 = EmployerCandidateNote.Create(rel.Id, recruiterId, "First note", DateTime.UtcNow.AddMinutes(-10));
        var note2 = EmployerCandidateNote.Create(rel.Id, recruiterId, "Second note", DateTime.UtcNow);
        _repo.Notes.Add(note1);
        _repo.Notes.Add(note2);

        var r = await _service.ListNotesAsync(
            new ListEmployerCandidateNotesRequest(rel.Id, recruiterId));

        Assert.True(r.IsSuccess);
        Assert.Equal(2, r.Notes.Count);
        Assert.Equal("Second note", r.Notes[0].Note);
        Assert.Equal("First note", r.Notes[1].Note);
    }
}

public sealed class EmployerCandidateTagsServiceTests
{
    private sealed class InMemoryEmployerCandidateTagsRepository : IEmployerCandidateTagsRepository
    {
        public readonly Dictionary<Guid, EmployerCandidateTag> Tags = new();
        public readonly Dictionary<Guid, EmployerCandidateRelationship> Relationships = new();
        public readonly Dictionary<(Guid OrgId, Guid CandidateId), EmployerCandidateRelationship> RelationshipsByPair = new();
        public readonly Dictionary<(Guid OrgId, Guid UserId), OrganisationMembership> Memberships = new();
        public readonly List<EmployerCandidateTagAssignment> Assignments = new();

        public Task<EmployerCandidateTag?> GetTagByIdAsync(Guid tagId, CancellationToken ct = default)
        {
            Tags.TryGetValue(tagId, out var tag);
            return Task.FromResult(tag);
        }

        public Task<EmployerCandidateTag?> GetTagByNameAsync(Guid organisationId, string name, CancellationToken ct = default)
        {
            var tag = Tags.Values.FirstOrDefault(t =>
                t.OrganisationId == organisationId &&
                string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(tag);
        }

        public Task<IReadOnlyList<EmployerCandidateTag>> GetTagsByOrganisationAsync(Guid organisationId, CancellationToken ct = default)
        {
            IReadOnlyList<EmployerCandidateTag> list = Tags.Values
                .Where(t => t.OrganisationId == organisationId)
                .OrderBy(t => t.Name)
                .ToList();
            return Task.FromResult(list);
        }

        public Task<EmployerCandidateRelationship?> GetRelationshipByIdAsync(Guid relationshipId, CancellationToken ct = default)
        {
            Relationships.TryGetValue(relationshipId, out var rel);
            return Task.FromResult(rel);
        }

        public Task<EmployerCandidateRelationship?> GetRelationshipAsync(Guid organisationId, Guid candidateProfileId, CancellationToken ct = default)
        {
            RelationshipsByPair.TryGetValue((organisationId, candidateProfileId), out var rel);
            return Task.FromResult(rel);
        }

        public Task<OrganisationMembership?> GetMembershipAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
        {
            Memberships.TryGetValue((organisationId, userAccountId), out var m);
            return Task.FromResult(m);
        }

        public Task SaveTagAsync(EmployerCandidateTag tag, CancellationToken ct = default)
        {
            Tags[tag.Id] = tag;
            return Task.CompletedTask;
        }

        public Task SaveRelationshipAssignmentAsync(
            EmployerCandidateRelationship relationship,
            EmployerCandidateTagAssignment assignment,
            CancellationToken ct = default)
        {
            if (!Assignments.Any(a => a.EmployerCandidateRelationshipId == assignment.EmployerCandidateRelationshipId &&
                                      a.EmployerCandidateTagId == assignment.EmployerCandidateTagId))
            {
                Assignments.Add(assignment);
            }
            Relationships[relationship.Id] = relationship;
            RelationshipsByPair[(relationship.OrganisationId, relationship.CandidateProfileId)] = relationship;
            return Task.CompletedTask;
        }

        public Task RemoveRelationshipAssignmentAsync(
            EmployerCandidateRelationship relationship,
            Guid tagId,
            CancellationToken ct = default)
        {
            Assignments.RemoveAll(a => a.EmployerCandidateRelationshipId == relationship.Id &&
                                       a.EmployerCandidateTagId == tagId);
            Relationships[relationship.Id] = relationship;
            RelationshipsByPair[(relationship.OrganisationId, relationship.CandidateProfileId)] = relationship;
            return Task.CompletedTask;
        }
    }

    private readonly InMemoryEmployerCandidateTagsRepository _repo = new();
    private readonly EmployerCandidateTagsService _service;

    public EmployerCandidateTagsServiceTests()
    {
        _service = new EmployerCandidateTagsService(_repo, NullLogger<EmployerCandidateTagsService>.Instance);
    }

    [Fact]
    public async Task CreateTag_ValidationFailures_ReturnsValidationFailed()
    {
        var r1 = await _service.CreateTagAsync(new CreateEmployerCandidateTagRequest(Guid.Empty, "Night Shift"));
        Assert.False(r1.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.ValidationFailed, r1.ErrorCode);

        var r2 = await _service.CreateTagAsync(new CreateEmployerCandidateTagRequest(Guid.NewGuid(), "   "));
        Assert.False(r2.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.ValidationFailed, r2.ErrorCode);

        var longName = new string('T', EmployerCandidateTag.MaxNameLength + 1);
        var r3 = await _service.CreateTagAsync(new CreateEmployerCandidateTagRequest(Guid.NewGuid(), longName));
        Assert.False(r3.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.ValidationFailed, r3.ErrorCode);
    }

    [Fact]
    public async Task CreateTag_CallerLacksPermission_ReturnsForbidden()
    {
        var orgId = Guid.NewGuid();
        var callerId = Guid.NewGuid();

        var viewerMembership = OrganisationMembership.Create(orgId, callerId, OrganisationRole.Viewer);
        _repo.Memberships[(orgId, callerId)] = viewerMembership;

        var r = await _service.CreateTagAsync(
            new CreateEmployerCandidateTagRequest(orgId, "Immediate Joiner", CallerUserId: callerId));

        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.Forbidden, r.ErrorCode);
    }

    [Fact]
    public async Task CreateTag_ValidRecruiter_CreatesTagSuccessfully()
    {
        var orgId = Guid.NewGuid();
        var callerId = Guid.NewGuid();

        var recruiterMembership = OrganisationMembership.Create(orgId, callerId, OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, callerId)] = recruiterMembership;

        var r = await _service.CreateTagAsync(
            new CreateEmployerCandidateTagRequest(orgId, "Immediate Joiner", CallerUserId: callerId));

        Assert.True(r.IsSuccess);
        Assert.NotNull(r.Tag);
        Assert.Equal(orgId, r.Tag.OrganisationId);
        Assert.Equal("Immediate Joiner", r.Tag.Name);
        Assert.Single(_repo.Tags);
    }

    [Fact]
    public async Task CreateTag_ExistingName_ReturnsExistingTagIdempotently()
    {
        var orgId = Guid.NewGuid();
        var existingTag = EmployerCandidateTag.Create(orgId, "Urgent Requirement");
        _repo.Tags[existingTag.Id] = existingTag;

        var r = await _service.CreateTagAsync(
            new CreateEmployerCandidateTagRequest(orgId, "urgent requirement"));

        Assert.True(r.IsSuccess);
        Assert.Equal(existingTag.Id, r.Tag!.Id);
        Assert.Single(_repo.Tags);
    }

    [Fact]
    public async Task AssignTag_ValidationFailures_ReturnsValidationFailed()
    {
        var r1 = await _service.AssignTagAsync(
            new AssignEmployerCandidateTagRequest(Guid.NewGuid(), Guid.Empty, Guid.NewGuid()));
        Assert.False(r1.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.ValidationFailed, r1.ErrorCode);

        var r2 = await _service.AssignTagAsync(
            new AssignEmployerCandidateTagRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty));
        Assert.False(r2.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.ValidationFailed, r2.ErrorCode);
    }

    [Fact]
    public async Task AssignTag_RelationshipNotFound_ReturnsRelationshipNotFound()
    {
        var r = await _service.AssignTagAsync(
            new AssignEmployerCandidateTagRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));
        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.RelationshipNotFound, r.ErrorCode);
    }

    [Fact]
    public async Task AssignTag_RelationshipBlocked_ReturnsCandidateBlocked()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening);
        rel.Block();
        _repo.Relationships[rel.Id] = rel;

        var r = await _service.AssignTagAsync(
            new AssignEmployerCandidateTagRequest(rel.Id, Guid.NewGuid(), Guid.NewGuid()));

        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.CandidateBlocked, r.ErrorCode);
    }

    [Fact]
    public async Task AssignTag_TagNotFound_ReturnsTagNotFound()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening);
        _repo.Relationships[rel.Id] = rel;

        var r = await _service.AssignTagAsync(
            new AssignEmployerCandidateTagRequest(rel.Id, Guid.NewGuid(), Guid.NewGuid()));

        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.TagNotFound, r.ErrorCode);
    }

    [Fact]
    public async Task AssignTag_TagBelongsToDifferentOrganisation_ReturnsForbidden()
    {
        var orgId1 = Guid.NewGuid();
        var orgId2 = Guid.NewGuid();
        var candidateId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId1, candidateId, RelationshipStage.Screening);
        _repo.Relationships[rel.Id] = rel;

        var tagOtherOrg = EmployerCandidateTag.Create(orgId2, "Cross Org Tag");
        _repo.Tags[tagOtherOrg.Id] = tagOtherOrg;

        var r = await _service.AssignTagAsync(
            new AssignEmployerCandidateTagRequest(rel.Id, tagOtherOrg.Id, Guid.NewGuid()));

        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.Forbidden, r.ErrorCode);
    }

    [Fact]
    public async Task AssignTag_AssigningUserLacksPermission_ReturnsForbidden()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var viewerUserId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening);
        _repo.Relationships[rel.Id] = rel;

        var tag = EmployerCandidateTag.Create(orgId, "Night Shift");
        _repo.Tags[tag.Id] = tag;

        var viewerMembership = OrganisationMembership.Create(orgId, viewerUserId, OrganisationRole.Viewer);
        _repo.Memberships[(orgId, viewerUserId)] = viewerMembership;

        var r = await _service.AssignTagAsync(
            new AssignEmployerCandidateTagRequest(rel.Id, tag.Id, viewerUserId));

        Assert.False(r.IsSuccess);
        Assert.Equal(EmployerCandidateTagsErrorCodes.Forbidden, r.ErrorCode);
    }

    [Fact]
    public async Task AssignTag_ValidRecruiter_AssignsTagAndRecordsInteraction()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var recruiterId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening);
        _repo.Relationships[rel.Id] = rel;

        var tag = EmployerCandidateTag.Create(orgId, "Electrician Certified");
        _repo.Tags[tag.Id] = tag;

        var recruiterMembership = OrganisationMembership.Create(orgId, recruiterId, OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, recruiterId)] = recruiterMembership;

        var r = await _service.AssignTagAsync(
            new AssignEmployerCandidateTagRequest(rel.Id, tag.Id, recruiterId));

        Assert.True(r.IsSuccess);
        Assert.NotNull(r.Assignment);
        Assert.Equal(rel.Id, r.Assignment.RelationshipId);
        Assert.Equal(tag.Id, r.Assignment.TagId);
        Assert.Equal("Electrician Certified", r.Assignment.TagName);
        Assert.Equal(recruiterId, r.Assignment.AssignedByUserAccountId);
        Assert.Single(_repo.Assignments);
    }

    [Fact]
    public async Task UnassignTag_ValidRecruiter_RemovesTagAssignment()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var recruiterId = Guid.NewGuid();

        var rel = EmployerCandidateRelationship.Create(orgId, candidateId, RelationshipStage.Screening);
        _repo.Relationships[rel.Id] = rel;

        var tag = EmployerCandidateTag.Create(orgId, "Temporary");
        _repo.Tags[tag.Id] = tag;

        var recruiterMembership = OrganisationMembership.Create(orgId, recruiterId, OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, recruiterId)] = recruiterMembership;

        // Assign tag
        rel.AssignTag(tag.Id, recruiterId);
        _repo.Assignments.Add(EmployerCandidateTagAssignment.Create(rel.Id, tag.Id, recruiterId));

        var r = await _service.UnassignTagAsync(
            new UnassignEmployerCandidateTagRequest(rel.Id, tag.Id, CallerUserId: recruiterId));

        Assert.True(r.IsSuccess);
        Assert.Empty(_repo.Assignments);
    }

    [Fact]
    public async Task ListTags_ValidRecruiter_ReturnsOrganisationTags()
    {
        var orgId = Guid.NewGuid();
        var callerId = Guid.NewGuid();

        var recruiterMembership = OrganisationMembership.Create(orgId, callerId, OrganisationRole.Recruiter);
        _repo.Memberships[(orgId, callerId)] = recruiterMembership;

        var t1 = EmployerCandidateTag.Create(orgId, "Night Shift Ready");
        var t2 = EmployerCandidateTag.Create(orgId, "Immediate Joiner");
        _repo.Tags[t1.Id] = t1;
        _repo.Tags[t2.Id] = t2;

        var r = await _service.ListTagsAsync(new ListEmployerCandidateTagsRequest(orgId, callerId));

        Assert.True(r.IsSuccess);
        Assert.Equal(2, r.Tags.Count);
        Assert.Equal("Immediate Joiner", r.Tags[0].Name);
        Assert.Equal("Night Shift Ready", r.Tags[1].Name);
    }
}




