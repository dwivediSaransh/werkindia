using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Application.Features.E13.Implement;
using IndiaWorks.Application.Features.E13.Queue;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E13;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E13;

/// <summary>
/// Integration tests for IW8-247: block and report GraphQL operations.
/// Repository dependencies are replaced with in-memory fakes (no database
/// required); pattern matches IndiaWorks.IntegrationTests.GraphQL.E11.
/// </summary>
public sealed partial class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly InMemoryCandidateOrganisationBlockRepository _blockRepository = new();
    private readonly InMemoryOrganisationMembershipRepository _membershipRepository = new();
    private readonly InMemoryJobModerationReviewRepository _reviewRepository = new();
    private readonly InMemoryOrganisationRepository _organisationRepository = new();
    private readonly InMemoryAdminAuditStore _auditStore = new();

    private static readonly Guid AdminOrganisationId = new("11111111-1111-1111-1111-111111111111");
    private static readonly Guid CallerUserId = new("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CandidateProfileId = new("33333333-3333-3333-3333-333333333333");

    public ExposeGraphQLTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["IndiaWorks:Security:PlatformAdminUserIds:0"] = CallerUserId.ToString(),
                    ["ConnectionStrings:IndiaWorksDb"] = "Server=localhost;Database=IndiaWorks_Test;Trusted_Connection=True;TrustServerCertificate=True;"
                });
            });
            builder.ConfigureServices(services =>
            {
                // Replace the base (EF) registrations with the in-memory doubles so
                // the block/report GraphQL operations exercise the intended store
                // without touching the database.
                var replaceDescriptors = services.Where(d =>
                    d.ServiceType == typeof(ICandidateOrganisationBlockRepository) ||
                    d.ServiceType == typeof(IOrganisationMembershipRepository) ||
                    d.ServiceType == typeof(IJobModerationReviewRepository) ||
                    d.ServiceType == typeof(IOrganisationRepository) ||
                    d.ServiceType == typeof(IAdminAuditStore))
                    .ToList();
                foreach (var descriptor in replaceDescriptors)
                {
                    services.Remove(descriptor);
                }
                services.AddSingleton<ICandidateOrganisationBlockRepository>(_blockRepository);
                services.AddSingleton<IOrganisationMembershipRepository>(_membershipRepository);
                services.AddSingleton<IJobModerationReviewRepository>(_reviewRepository);
                services.AddSingleton<IOrganisationRepository>(_organisationRepository);
                services.AddSingleton<IAdminAuditStore>(_auditStore);
                services.AddSingleton<IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository>(new ModerationJobStore(_reviewRepository));

            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, CallerUserId, "Admin");
    }

    private sealed class ModerationJobStore(InMemoryJobModerationReviewRepository reviews) : IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository
    {
        public async Task<IndiaWorks.Domain.E05.JobPosting?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            if (await reviews.GetByJobPostingIdAsync(id, ct) is null) return null;
            var job = IndiaWorks.Domain.E05.JobPosting.Create(AdminOrganisationId, "Synthetic moderation job", "Synthetic description", IndiaWorks.Domain.E05.EngagementMode.FullTime);
            typeof(IndiaWorks.Domain.E05.JobPosting).GetProperty("Id")!.SetValue(job, id);
            return job;
        }
        public Task AddAsync(IndiaWorks.Domain.E05.JobPosting job, CancellationToken ct = default) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    // ------------------------------------------------------------------
    // Happy path
    // ------------------------------------------------------------------

    [Fact]
    public async Task BlockCandidate_HappyPath_ReturnsSuccessAndPersistsActive()
    {
        // Arrange: authorised admin membership for the target organisation
        var membership = OrganisationMembership.Create(AdminOrganisationId, CallerUserId, OrganisationRole.Admin);
        var store = _blockRepository;
        await _membershipRepository.AddAsync(membership);

        var request = new
        {
            query = @"
                mutation BlockCandidate($input: CandidateBlockInput!) {
                    blockCandidate(input: $input) {
                        isSuccess
                        organisationId
                        candidateProfileId
                        status
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = AdminOrganisationId.ToString(),
                    candidateProfileId = CandidateProfileId.ToString(),
                    action = "Block",
                    callerUserAccountId = CallerUserId.ToString(),
                    reason = "Safety boundary"
                }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert: no GraphQL errors
        Assert.False(body.TryGetProperty("errors", out _), "Expected no GraphQL errors");

        // Act: assert returned result
        var data = body.GetProperty("data").GetProperty("blockCandidate");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal(AdminOrganisationId.ToString(), data.GetProperty("organisationId").GetString());
        Assert.Equal(CandidateProfileId.ToString(), data.GetProperty("candidateProfileId").GetString());
        Assert.Equal("Active", data.GetProperty("status").GetString());
        Assert.Null(data.GetProperty("errorCode").GetString());
        Assert.Null(data.GetProperty("errorMessage").GetString());

        // Assert: state persisted in the repository (one row, Active, correct initiator)
        Assert.Single(store.Blocks);
        var persisted = store.Blocks.Values.First(b => b.OrganisationId == AdminOrganisationId && b.CandidateProfileId == CandidateProfileId);
        Assert.Equal(CandidateProfileId, persisted.CandidateProfileId);
        Assert.Equal(AdminOrganisationId, persisted.OrganisationId);
        Assert.Equal(CallerUserId, persisted.InitiatorUserId);
        Assert.Equal(CandidateOrganisationBlockStatus.Active, persisted.Status);
    }

    [Fact]
    public async Task BlockCandidate_Unblock_HappyPath_ReturnsSuccessAndPersistsInactive()
    {
        // existing active block to be removed by this operation.
        var membership = OrganisationMembership.Create(AdminOrganisationId, CallerUserId, OrganisationRole.Admin);
        var store = _blockRepository;
        await _membershipRepository.AddAsync(membership);

        var block = CandidateOrganisationBlock.Create(
            organisationId: AdminOrganisationId,
            candidateProfileId: CandidateProfileId,
            initiatorUserId: CallerUserId);
        await store.AddAsync(block);

        var request = new
        {
            query = @"
                mutation BlockCandidate($input: CandidateBlockInput!) {
                    blockCandidate(input: $input) {
                        isSuccess
                        status
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = AdminOrganisationId.ToString(),
                    candidateProfileId = CandidateProfileId.ToString(),
                    action = "Unblock",
                    callerUserAccountId = CallerUserId.ToString(),
                    reason = "No longer needed"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("errors", out _), "Expected no GraphQL errors");

        var data = body.GetProperty("data").GetProperty("blockCandidate");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Inactive", data.GetProperty("status").GetString());
        Assert.Null(data.GetProperty("errorCode").GetString());
        Assert.Null(data.GetProperty("errorMessage").GetString());

        Assert.Single(store.Blocks);
        Assert.Equal(CandidateOrganisationBlockStatus.Inactive, store.Blocks.Values.First(b => b.OrganisationId == AdminOrganisationId && b.CandidateProfileId == CandidateProfileId).Status);
    }

    // ------------------------------------------------------------------
    // Failure / edge cases
    // ------------------------------------------------------------------

    [Fact]
    public async Task BlockCandidate_UnauthenticatedCaller_ReturnsUnauthenticated()
    {
        var request = new
        {
            query = @"
                mutation BlockCandidate($input: CandidateBlockInput!) {
                    blockCandidate(input: $input) {
                        isSuccess
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = AdminOrganisationId.ToString(),
                    candidateProfileId = CandidateProfileId.ToString(),
                    action = "Block"
                }
            }
        };

        var response = await _factory.CreateClient().PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors.EnumerateArray().First().GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("UNAUTHENTICATED", code);
    }

    [Fact]
    public async Task BlockCandidate_InvalidAction_ReturnsValidationFailed()
    {
        const string invalidAction = "private-action-marker";
        await _membershipRepository.AddAsync(OrganisationMembership.Create(AdminOrganisationId, CallerUserId, OrganisationRole.Admin));
        var request = new
        {
            query = @"
                mutation BlockCandidate($input: CandidateBlockInput!) {
                    blockCandidate(input: $input) {
                        isSuccess
                        errorCode
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = AdminOrganisationId.ToString(),
                    candidateProfileId = CandidateProfileId.ToString(),
                    action = invalidAction
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var error = errors.EnumerateArray().First();
        var code = error.GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("VALIDATION_FAILED", code);
        Assert.DoesNotContain(invalidAction, error.GetProperty("message").GetString());
    }

    [Fact]
    public async Task BlockCandidate_Unblock_NonBlockedCandidate_ReturnsActionNotAllowed()
    {
        // Arrange: authorised admin membership (required by the enforcement
        // service before any block/unblock action is attempted).
        var membership = OrganisationMembership.Create(AdminOrganisationId, CallerUserId, OrganisationRole.Admin);
        var store = _blockRepository;
        await _membershipRepository.AddAsync(membership);

        var request = new
        {
            query = @"
                mutation BlockCandidate($input: CandidateBlockInput!) {
                    blockCandidate(input: $input) {
                        isSuccess
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = AdminOrganisationId.ToString(),
                    candidateProfileId = CandidateProfileId.ToString(),
                    action = "Unblock",
                    callerUserAccountId = CallerUserId.ToString()
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var error = errors.EnumerateArray().First();
        Assert.Equal("ACTION_NOT_ALLOWED", error.GetProperty("extensions").GetProperty("code").GetString());
        Assert.Contains("not currently blocked", error.GetProperty("message").GetString());
    }

    [Fact]
    public async Task BlockCandidate_CallerWithoutTrustRole_ReturnsRoleNotAllowed()
    {
        // Arrange: member but only a Recruiter (cannot manage candidate blocks)
        var membership = OrganisationMembership.Create(AdminOrganisationId, CallerUserId, OrganisationRole.Recruiter);
        var store = _blockRepository;
        await _membershipRepository.AddAsync(membership);

        var request = new
        {
            query = @"
                mutation BlockCandidate($input: CandidateBlockInput!) {
                    blockCandidate(input: $input) {
                        isSuccess
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = AdminOrganisationId.ToString(),
                    candidateProfileId = CandidateProfileId.ToString(),
                    action = "Block",
                    callerUserAccountId = CallerUserId.ToString()
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors.EnumerateArray().First().GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("ROLE_NOT_ALLOWED", code);
        Assert.True(store.Blocks.Count == 0, "State must not be mutated for a denied operation.");
    }

    [Fact]
    public async Task BlockCandidate_ReasonTooLong_ReturnsValidationFailed()
    {
        var membership = OrganisationMembership.Create(AdminOrganisationId, CallerUserId, OrganisationRole.Admin);
        var store = _blockRepository;
        await _membershipRepository.AddAsync(membership);

        var request = new
        {
            query = @"
                mutation BlockCandidate($input: CandidateBlockInput!) {
                    blockCandidate(input: $input) {
                        isSuccess
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = AdminOrganisationId.ToString(),
                    candidateProfileId = CandidateProfileId.ToString(),
                    action = "Block",
                    callerUserAccountId = CallerUserId.ToString(),
                    reason = new string('x', CandidateOrganisationBlock.MaxReasonLength + 1)
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors.EnumerateArray().First().GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("VALIDATION_FAILED", code);
        Assert.True(store.Blocks.Count == 0, "State must not be mutated for a denied operation.");
    }

    // ------------------------------------------------------------------
    // Test doubles
    // ------------------------------------------------------------------

    private sealed class InMemoryCandidateOrganisationBlockRepository : ICandidateOrganisationBlockRepository
    {
        private readonly Dictionary<Guid, CandidateOrganisationBlock> _blocks = new();

        public IReadOnlyDictionary<Guid, CandidateOrganisationBlock> Blocks => _blocks;

        public Task<CandidateOrganisationBlock?> GetByOrganisationAndCandidateAsync(
            Guid organisationId, Guid candidateProfileId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_blocks.Values.FirstOrDefault(b =>
                b.OrganisationId == organisationId && b.CandidateProfileId == candidateProfileId));

        public Task AddAsync(CandidateOrganisationBlock block, CancellationToken cancellationToken = default)
        {
            _blocks[block.Id] = block;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryOrganisationMembershipRepository : IOrganisationMembershipRepository
    {
        private readonly Dictionary<(Guid OrganisationId, Guid UserAccountId), OrganisationMembership> _memberships =
            new();

        public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default)
        {
            _memberships[(membership.OrganisationId, membership.UserAccountId)] = membership;
            return Task.CompletedTask;
        }

        public Task<OrganisationMembership?> GetAsync(
            Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_memberships.TryGetValue((organisationId, userAccountId), out var m) ? m : null);

        public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(
            Guid userAccountId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrganisationMembership>>(
                _memberships.Where(kvp => kvp.Key.UserAccountId == userAccountId).Select(kvp => kvp.Value).ToList());

        public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(
            Guid organisationId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrganisationMembership>>(
                _memberships.Where(kvp => kvp.Key.OrganisationId == organisationId).Select(kvp => kvp.Value).ToList());

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobModerationReviewRepository : IJobModerationReviewRepository
    {
        private readonly List<JobModerationReview> _reviews = new();

        public Task AddAsync(JobModerationReview review, CancellationToken cancellationToken = default)
        {
            _reviews.Add(review);
            return Task.CompletedTask;
        }

        public Task<JobModerationReview?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<JobModerationReview?>(_reviews.FirstOrDefault(r => r.JobPostingId == jobPostingId));
        }

        public Task<IReadOnlyList<JobModerationReview>> GetPendingReviewsAsync(int first = 20, string? after = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<JobModerationReview>>(_reviews.Where(r => r.Status == ModerationStatus.Pending).ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryOrganisationRepository : IOrganisationRepository
    {
        private readonly Dictionary<Guid, Organisation> _organisations = new();

        public Task AddAsync(Organisation organisation, CancellationToken cancellationToken = default)
        {
            _organisations[organisation.Id] = organisation;
            return Task.CompletedTask;
        }

        public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_organisations.TryGetValue(id, out var o) ? o : null);

        public Task<IReadOnlyList<Organisation>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Organisation>>(_organisations.Values.Where(o => ids.Contains(o.Id)).ToList());

        public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Organisation>>(_organisations.Values.ToList());

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<bool> IsUserOrganisationMemberAsync(
            Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private sealed class InMemoryAdminAuditStore : IAdminAuditStore
    {
        private readonly List<AdminAuditRecord> _records = new();

        public IReadOnlyList<AdminAuditRecord> Records => _records;

        public Task RecordAsync(AdminAuditRecord record, CancellationToken cancellationToken = default)
        {
            _records.Add(record);
            return Task.CompletedTask;
        }
    }
}

public sealed partial class ExposeGraphQLTests
{
    [Fact]
    public async Task JobModerationQueue_ListsPendingReviews()
    {
        // Arrange: seed two pending reviews via the in-memory repository.
        var jobPostingId1 = Guid.Parse("11111111-1111-2222-3333-444455556666");
        var jobPostingId2 = Guid.Parse("11111111-1111-2222-3333-444455556667");

        var review1 = JobModerationReview.Create(jobPostingId1);
        var review2 = JobModerationReview.Create(jobPostingId2);

        await _reviewRepository.AddAsync(review1);
        await _reviewRepository.AddAsync(review2);
        await _reviewRepository.SaveChangesAsync();

        var request = new
        {
            query = @"
                query JobModerationQueue($first: Int = 20, $after: String) {
                    jobModerationQueue(first: $first, after: $after) {
                        totalCount
                        pageInfo {
                            hasNextPage
                            hasPreviousPage
                            startCursor
                            endCursor
                        }
                        edges {
                            cursor
                            node {
                                jobPostingId
                                jobTitle
                                organisationName
                                status
                                reason
                                createdAt
                            }
                        }
                    }
                }",
            variables = new { first = 10 }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert: no GraphQL errors
        Assert.False(body.TryGetProperty("errors", out _), "Expected no GraphQL errors");

        var data = body.GetProperty("data").GetProperty("jobModerationQueue");
        Assert.Equal(2, data.GetProperty("totalCount").GetInt32());

        var edges = data.GetProperty("edges");
        Assert.Equal(2, edges.GetArrayLength());

        var node1 = edges[0].GetProperty("node");
        Assert.Equal(jobPostingId1.ToString(), node1.GetProperty("jobPostingId").GetString());
        Assert.Equal("Pending", node1.GetProperty("status").GetString());

        var node2 = edges[1].GetProperty("node");
        Assert.Equal(jobPostingId2.ToString(), node2.GetProperty("jobPostingId").GetString());
        Assert.Equal("Pending", node2.GetProperty("status").GetString());
    }

    [Fact]
    public async Task ApproveJobModeration_HappyPath_ReturnsSuccessAndPersistsApproved()
    {
        // Arrange: authorised admin membership and a pending review in the repository.
        var moderatorOrgId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var callerUserId = new Guid("22222222-2222-2222-2222-222222222222");
        var jobPostingId = Guid.Parse("11111111-1111-2222-3333-444455556666");

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(moderatorOrgId, callerUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var review = JobModerationReview.Create(jobPostingId);
        await _reviewRepository.AddAsync(review);
        await _reviewRepository.SaveChangesAsync();

        var request = new
        {
            query = @"
                mutation ApproveJobModeration($input: JobModerationDecisionInput!) {
                    approveJobModeration(input: $input) {
                        success
                        reviewId
                        jobPostingId
                        status
                        reason
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    jobPostingId = jobPostingId.ToString(),
                    decision = "Approve",
                    reason = "Job meets all requirements.",
                    callerUserAccountId = callerUserId.ToString(),
                    organisationId = moderatorOrgId.ToString(),
                    correlationId = "test-correlation-123"
                }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert: no GraphQL errors
        Assert.False(body.TryGetProperty("errors", out _), "Expected no GraphQL errors");

        var data = body.GetProperty("data").GetProperty("approveJobModeration");
        Assert.True(data.GetProperty("success").GetBoolean());
        Assert.Equal(review.Id.ToString(), data.GetProperty("reviewId").GetString());
        Assert.Equal(jobPostingId.ToString(), data.GetProperty("jobPostingId").GetString());
        Assert.Equal(ModerationStatus.Approved.ToString(), data.GetProperty("status").GetString());
        Assert.Equal("Job meets all requirements.", data.GetProperty("reason").GetString());
        Assert.Null(data.GetProperty("errorCode").GetString());
        Assert.Null(data.GetProperty("errorMessage").GetString());

        // Assert: state persisted in the repository
        var persisted = await _reviewRepository.GetByJobPostingIdAsync(jobPostingId);
        Assert.NotNull(persisted);
        Assert.Equal(ModerationStatus.Approved, persisted!.Status);
        Assert.Equal("Job meets all requirements.", persisted.Reason);

        // Assert: audit entry recorded
        Assert.Single(_auditStore.Records, record => record.Outcome == "Success");
        Assert.Equal(new[] { "Started", "Completed" }, _auditStore.Records
            .Where(record => record.Action == "graphql.approveJobModeration")
            .Select(record => record.Outcome));
        Assert.All(_auditStore.Records, record => Assert.Equal(callerUserId, record.ActorUserAccountId));
    }

    [Fact]
    public async Task ApproveJobModeration_UnauthenticatedCaller_ReturnsUnauthenticated()
    {
        var request = new
        {
            query = @"
                mutation ApproveJobModeration($input: JobModerationDecisionInput!) {
                    approveJobModeration(input: $input) {
                        success
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    jobPostingId = JobPostingId1.ToString(),
                    decision = "Approve",
                    organisationId = ModeratorOrgId.ToString(),
                    correlationId = "test-correlation-123"
                }
            }
        };

        var response = await _factory.CreateClient().PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors.EnumerateArray().First().GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("UNAUTHENTICATED", code);
    }

    [Fact]
    public async Task ApproveJobModeration_CallerWithoutAdminRole_ReturnsForbidden()
    {
        await _membershipRepository.AddAsync(OrganisationMembership.Create(ModeratorOrgId, CallerUserId, OrganisationRole.Recruiter));
        await _membershipRepository.SaveChangesAsync();

        var review = JobModerationReview.Create(JobPostingId1);
        await _reviewRepository.AddAsync(review);
        await _reviewRepository.SaveChangesAsync();

        var request = new
        {
            query = @"
                mutation ApproveJobModeration($input: JobModerationDecisionInput!) {
                    approveJobModeration(input: $input) {
                        success
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    jobPostingId = JobPostingId1.ToString(),
                    decision = "Approve",
                    reason = "Job meets all requirements.",
                    callerUserAccountId = CallerUserId.ToString(),
                    organisationId = ModeratorOrgId.ToString(),
                    correlationId = "test-correlation-123"
                }
            }
        };

        _client.SignIn(_factory, CallerUserId, "Employer");
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var error = errors.EnumerateArray().First();
        Assert.Equal("FORBIDDEN", error.GetProperty("extensions").GetProperty("code").GetString());
        Assert.True(stateUnchanged(review), "State must not be mutated for a denied operation.");
    }

    [Fact]
    public async Task RejectJobModeration_ReasonRequired_ReturnsValidationFailed()
    {
        await _membershipRepository.AddAsync(OrganisationMembership.Create(ModeratorOrgId, CallerUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var review = JobModerationReview.Create(JobPostingId2);
        await _reviewRepository.AddAsync(review);
        await _reviewRepository.SaveChangesAsync();

        var request = new
        {
            query = @"
                mutation RejectJobModeration($input: JobModerationDecisionInput!) {
                    rejectJobModeration(input: $input) {
                        success
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    jobPostingId = JobPostingId2.ToString(),
                    decision = "Reject",
                    callerUserAccountId = CallerUserId.ToString(),
                    organisationId = ModeratorOrgId.ToString(),
                    correlationId = "test-correlation-123"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors.EnumerateArray().First().GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("REASON_REQUIRED", code);
        Assert.True(stateUnchanged(review), "State must not be mutated for a denied operation.");
    }

    [Fact]
    public async Task ApproveJobModeration_JobNotFound_ReturnsTargetNotFound()
    {
        await _membershipRepository.AddAsync(OrganisationMembership.Create(ModeratorOrgId, CallerUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var request = new
        {
            query = @"
                mutation ApproveJobModeration($input: JobModerationDecisionInput!) {
                    approveJobModeration(input: $input) {
                        success
                        jobPostingId
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    jobPostingId = Guid.NewGuid().ToString(),
                    decision = "Approve",
                    reason = "Job meets all requirements.",
                    callerUserAccountId = CallerUserId.ToString(),
                    organisationId = ModeratorOrgId.ToString(),
                    correlationId = "test-correlation-123"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors.EnumerateArray().First().GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("JOB_POSTING_NOT_FOUND", code);
    }

    [Fact]
    public async Task SuspendJobModeration_ReasonRequired_ReturnsValidationFailed()
    {
        await _membershipRepository.AddAsync(OrganisationMembership.Create(ModeratorOrgId, CallerUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var review = JobModerationReview.Create(JobPostingId1);
        await _reviewRepository.AddAsync(review);
        await _reviewRepository.SaveChangesAsync();

        var request = new
        {
            query = @"
                mutation SuspendJobModeration($input: JobModerationDecisionInput!) {
                    suspendJobModeration(input: $input) {
                        success
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    jobPostingId = JobPostingId1.ToString(),
                    decision = "Suspend",
                    callerUserAccountId = CallerUserId.ToString(),
                    organisationId = ModeratorOrgId.ToString(),
                    correlationId = "test-correlation-123"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors.EnumerateArray().First().GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("REASON_REQUIRED", code);
        Assert.True(stateUnchanged(review), "State must not be mutated for a denied operation.");
    }

    [Fact]
    public async Task RejectJobModeration_HappyPath_ReturnsSuccessAndPersistsRejected()
    {
        var moderatorOrgId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var callerUserId = new Guid("22222222-2222-2222-2222-222222222222");
        var jobPostingId = Guid.Parse("11111111-1111-2222-3333-444455556668");

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(moderatorOrgId, callerUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var review = JobModerationReview.Create(jobPostingId);
        await _reviewRepository.AddAsync(review);
        await _reviewRepository.SaveChangesAsync();

        var request = new
        {
            query = @"
                mutation RejectJobModeration($input: JobModerationDecisionInput!) {
                    rejectJobModeration(input: $input) {
                        success
                        reviewId
                        jobPostingId
                        status
                        reason
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    jobPostingId = jobPostingId.ToString(),
                    decision = "Reject",
                    reason = "Misleading job description.",
                    callerUserAccountId = callerUserId.ToString(),
                    organisationId = moderatorOrgId.ToString(),
                    correlationId = "test-correlation-456"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("errors", out _), "Expected no GraphQL errors");
        var data = body.GetProperty("data").GetProperty("rejectJobModeration");
        Assert.True(data.GetProperty("success").GetBoolean());
        Assert.Equal(ModerationStatus.Rejected.ToString(), data.GetProperty("status").GetString());
        Assert.Equal("Misleading job description.", data.GetProperty("reason").GetString());

        var persisted = await _reviewRepository.GetByJobPostingIdAsync(jobPostingId);
        Assert.NotNull(persisted);
        Assert.Equal(ModerationStatus.Rejected, persisted!.Status);
    }

    [Fact]
    public async Task SuspendJobModeration_HappyPath_ReturnsSuccessAndPersistsSuspended()
    {
        var moderatorOrgId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var callerUserId = new Guid("22222222-2222-2222-2222-222222222222");
        var jobPostingId = Guid.Parse("11111111-1111-2222-3333-444455556669");

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(moderatorOrgId, callerUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var review = JobModerationReview.Create(jobPostingId);
        await _reviewRepository.AddAsync(review);
        await _reviewRepository.SaveChangesAsync();

        var request = new
        {
            query = @"
                mutation SuspendJobModeration($input: JobModerationDecisionInput!) {
                    suspendJobModeration(input: $input) {
                        success
                        reviewId
                        jobPostingId
                        status
                        reason
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    jobPostingId = jobPostingId.ToString(),
                    decision = "Suspend",
                    reason = "Employer verification pending.",
                    callerUserAccountId = callerUserId.ToString(),
                    organisationId = moderatorOrgId.ToString(),
                    correlationId = "test-correlation-789"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("errors", out _), "Expected no GraphQL errors");
        var data = body.GetProperty("data").GetProperty("suspendJobModeration");
        Assert.True(data.GetProperty("success").GetBoolean());
        Assert.Equal(ModerationStatus.Suspended.ToString(), data.GetProperty("status").GetString());
        Assert.Equal("Employer verification pending.", data.GetProperty("reason").GetString());

        var persisted = await _reviewRepository.GetByJobPostingIdAsync(jobPostingId);
        Assert.NotNull(persisted);
        Assert.Equal(ModerationStatus.Suspended, persisted!.Status);
    }

    public static readonly Guid JobPostingId1 = new("11111111-1111-2222-3333-444455556666");
    public static readonly Guid JobPostingId2 = new("11111111-1111-2222-3333-444455556667");
    public static readonly Guid ModeratorOrgId = new("11111111-1111-1111-1111-111111111111");

    private static bool stateUnchanged(JobModerationReview review) =>
        review.Status == ModerationStatus.Pending;

    // ------------------------------------------------------------------
    // IW8-251: Organisation Verification / Admin Operations Tests
    // ------------------------------------------------------------------

    [Fact]
    public async Task OrganisationVerificationEvidence_HappyPath_ReturnsEvidenceAndCommercialFingerprintStatus()
    {
        var org = Organisation.Create("Acme Logistics Pvt Ltd", "Acme Logistics");
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("27AABCU9603R1ZM"));
        var id = OrganisationIdentifier.Create(org.Id, IdentifierType.Gstin, hash, "27AABCU****1ZM");
        var field = typeof(Organisation).GetField("_identifiers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var list = (List<OrganisationIdentifier>)field!.GetValue(org)!;
        list.Add(id);

        await _organisationRepository.AddAsync(org);
        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(org.Id, CallerUserId, OrganisationRole.Admin));

        var request = new
        {
            query = @"
                query GetEvidence($organisationId: UUID!, $callerId: UUID!) {
                    organisationVerificationEvidence(organisationId: $organisationId, callerUserAccountId: $callerId) {
                        organisationId
                        legalName
                        tradeName
                        verificationStatus
                        commercialFingerprint {
                            hasFingerprint
                            fingerprintHex
                            verifiedIdentifierCount
                        }
                        identifiers {
                            id
                            identifierType
                            maskedDisplay
                            verificationStatus
                        }
                    }
                }",
            variables = new
            {
                organisationId = org.Id,
                callerId = CallerUserId
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("errors", out _), "Expected no GraphQL errors");
        var data = body.GetProperty("data").GetProperty("organisationVerificationEvidence");
        Assert.Equal(org.Id.ToString(), data.GetProperty("organisationId").GetString());
        Assert.Equal("Acme Logistics Pvt Ltd", data.GetProperty("legalName").GetString());
        Assert.Equal("Unverified", data.GetProperty("verificationStatus").GetString());
        var fingerprint = data.GetProperty("commercialFingerprint");
        Assert.False(fingerprint.GetProperty("hasFingerprint").GetBoolean());
        Assert.Equal(0, fingerprint.GetProperty("verifiedIdentifierCount").GetInt32());
        var identifiers = data.GetProperty("identifiers");
        Assert.Equal(1, identifiers.GetArrayLength());
        Assert.Equal("Gstin", identifiers[0].GetProperty("identifierType").GetString());
        Assert.Equal("27AABCU****1ZM", identifiers[0].GetProperty("maskedDisplay").GetString());
    }

    [Fact]
    public async Task ApproveOrganisationVerification_HappyPath_ApprovesAndRecomputesFingerprintAndAudits()
    {
        var org = Organisation.Create("Bharat Freight Ltd", "Bharat Freight");
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("29AABCB1234F1Z5"));
        var id = OrganisationIdentifier.Create(org.Id, IdentifierType.Gstin, hash, "29AABCB****1Z5");
        var field = typeof(Organisation).GetField("_identifiers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var list = (List<OrganisationIdentifier>)field!.GetValue(org)!;
        list.Add(id);

        await _organisationRepository.AddAsync(org);
        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(org.Id, CallerUserId, OrganisationRole.Admin));

        var request = new
        {
            query = @"
                mutation ApproveVerification($input: ApproveOrganisationVerificationInput!) {
                    approveOrganisationVerification(input: $input) {
                        success
                        organisationId
                        status
                        reason
                        commercialFingerprint {
                            hasFingerprint
                            fingerprintHex
                            verifiedIdentifierCount
                        }
                        errorCode
                        errorMessage
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = org.Id,
                    callerUserAccountId = CallerUserId,
                    reason = "Valid GST certificate verified via GST portal.",
                    correlationId = "corr-approve-001"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("errors", out _), "Expected no GraphQL errors");
        var data = body.GetProperty("data").GetProperty("approveOrganisationVerification");
        Assert.True(data.GetProperty("success").GetBoolean());
        Assert.Equal("Verified", data.GetProperty("status").GetString());
        var fingerprint = data.GetProperty("commercialFingerprint");
        Assert.True(fingerprint.GetProperty("hasFingerprint").GetBoolean());
        Assert.NotNull(fingerprint.GetProperty("fingerprintHex").GetString());
        Assert.Equal(1, fingerprint.GetProperty("verifiedIdentifierCount").GetInt32());

        // Verify persisted state
        var persisted = await _organisationRepository.GetByIdAsync(org.Id);
        Assert.NotNull(persisted);
        Assert.Equal(VerificationStatus.Verified, persisted!.VerificationStatus);
        Assert.NotNull(persisted.CommercialIdentityFingerprint);

        // Verify audit record
        var audit = _auditStore.Records.FirstOrDefault(r => r.Action == "ApproveOrganisationVerification" && r.OrganisationId == org.Id);
        Assert.NotNull(audit);
        Assert.Equal("Success", audit!.Outcome);
    }

    [Fact]
    public async Task ApproveOrganisationVerification_CallerWithoutAdminRole_ReturnsForbidden()
    {
        var org = Organisation.Create("Unverified Startup Inc");
        await _organisationRepository.AddAsync(org);
        var nonAdminUserId = Guid.NewGuid();
        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(org.Id, nonAdminUserId, OrganisationRole.Recruiter));

        var request = new
        {
            query = @"
                mutation ApproveVerification($input: ApproveOrganisationVerificationInput!) {
                    approveOrganisationVerification(input: $input) {
                        success
                        organisationId
                        status
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = org.Id,
                    callerUserAccountId = nonAdminUserId,
                    reason = "Trying to approve without admin role."
                }
            }
        };

        _client.SignIn(_factory, nonAdminUserId, "Employer");
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors[0].GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("FORBIDDEN", code);
    }

    [Fact]
    public async Task RejectOrganisationVerification_ReasonRequired_ReturnsValidationFailed()
    {
        var org = Organisation.Create("Suspicious Co");
        await _organisationRepository.AddAsync(org);
        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(org.Id, CallerUserId, OrganisationRole.Owner));

        var request = new
        {
            query = @"
                mutation RejectVerification($input: RejectOrganisationVerificationInput!) {
                    rejectOrganisationVerification(input: $input) {
                        success
                        organisationId
                        status
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = org.Id,
                    callerUserAccountId = CallerUserId,
                    reason = "   "
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors[0].GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("REASON_REQUIRED", code);
    }

    [Fact]
    public async Task RejectOrganisationVerification_HappyPath_RejectsAndAudits()
    {
        var org = Organisation.Create("Bogus Enterprise Ltd");
        await _organisationRepository.AddAsync(org);
        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(org.Id, CallerUserId, OrganisationRole.Owner));

        var request = new
        {
            query = @"
                mutation RejectVerification($input: RejectOrganisationVerificationInput!) {
                    rejectOrganisationVerification(input: $input) {
                        success
                        organisationId
                        status
                        reason
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = org.Id,
                    callerUserAccountId = CallerUserId,
                    reason = "Fake CIN and mismatched address."
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("errors", out _), "Expected no GraphQL errors");
        var data = body.GetProperty("data").GetProperty("rejectOrganisationVerification");
        Assert.True(data.GetProperty("success").GetBoolean());
        Assert.Equal("Rejected", data.GetProperty("status").GetString());
        Assert.Equal("Fake CIN and mismatched address.", data.GetProperty("reason").GetString());

        var persisted = await _organisationRepository.GetByIdAsync(org.Id);
        Assert.NotNull(persisted);
        Assert.Equal(VerificationStatus.Rejected, persisted!.VerificationStatus);

        var audit = _auditStore.Records.FirstOrDefault(r => r.Action == "RejectOrganisationVerification" && r.OrganisationId == org.Id);
        Assert.NotNull(audit);
        Assert.Equal("Success", audit!.Outcome);
    }

    [Fact]
    public async Task ApproveOrganisationVerification_OrganisationNotFound_ReturnsOrganisationNotFound()
    {
        var unknownOrgId = Guid.NewGuid();
        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(unknownOrgId, CallerUserId, OrganisationRole.Admin));

        var request = new
        {
            query = @"
                mutation ApproveVerification($input: ApproveOrganisationVerificationInput!) {
                    approveOrganisationVerification(input: $input) {
                        success
                        organisationId
                    }
                }",
            variables = new
            {
                input = new
                {
                    organisationId = unknownOrgId,
                    callerUserAccountId = CallerUserId,
                    reason = "Valid"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var code = errors[0].GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("ORGANISATION_NOT_FOUND", code);
    }

    [Fact]
    public async Task BlockCandidate_ExceedingRateLimit_ReturnsRateLimited()
    {
        var rateLimitCaller = Guid.Parse("44444444-4444-4444-4444-444444444444");
        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(AdminOrganisationId, rateLimitCaller, OrganisationRole.Admin));

        using var client = _factory.CreateClient();
        client.SignIn(_factory, rateLimitCaller, "Admin");

        const string query = @"
            mutation BlockCandidate($input: CandidateBlockInput!) {
                blockCandidate(input: $input) {
                    isSuccess
                    status
                    errorCode
                }
            }";

        for (var attempt = 1; attempt <= 30; attempt++)
        {
            using var response = await client.PostAsJsonAsync("/graphql", new
            {
                query,
                variables = new
                {
                    input = new
                    {
                        organisationId = AdminOrganisationId.ToString(),
                        candidateProfileId = Guid.NewGuid().ToString(),
                        action = "Block",
                        callerUserAccountId = rateLimitCaller.ToString(),
                        reason = $"Rate limit probe {attempt}."
                    }
                }
            });
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(body.TryGetProperty("errors", out _), $"attempt {attempt} should be allowed");
        }

        using var throttledResponse = await client.PostAsJsonAsync("/graphql", new
        {
            query,
            variables = new
            {
                input = new
                {
                    organisationId = AdminOrganisationId.ToString(),
                    candidateProfileId = Guid.NewGuid().ToString(),
                    action = "Block",
                    callerUserAccountId = rateLimitCaller.ToString(),
                    reason = "Rate limit probe 31."
                }
            }
        });
        throttledResponse.EnsureSuccessStatusCode();

        var throttled = await throttledResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(throttled.TryGetProperty("errors", out var errors));
        Assert.Equal("RATE_LIMITED", errors[0].GetProperty("extensions").GetProperty("code").GetString());
        Assert.Equal(30, _blockRepository.Blocks.Count);
    }
}
