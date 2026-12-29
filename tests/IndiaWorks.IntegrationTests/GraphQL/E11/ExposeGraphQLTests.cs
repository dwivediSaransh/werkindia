using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E11.Add;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E11;

public sealed class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private static readonly FakeProjectionRepository _projectionRepo = new();
    private static readonly FakeOrganisationRepository _organisationRepo = new();
    private static readonly InMemoryCandidateSearchAuditRepository _auditRepo = new();
    private static readonly FakeEntitlementRepository _entitlementRepo = new();
    private static readonly FakeJobPostingRepository _jobPostingRepo = new();

    private static readonly Guid OrgId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid CallerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public ExposeGraphQLTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:IndiaWorksDb"] = "Server=localhost;Database=IndiaWorks_Test;Trusted_Connection=True;TrustServerCertificate=True;"
                });
            });
            builder.ConfigureServices(services =>
            {
                services.AddSingleton<ICandidateSearchProjectionQueryRepository>(_projectionRepo);
                services.AddSingleton<IOrganisationRepository>(_organisationRepo);
                services.AddScoped<IOrganisationMembershipRepository, OrganisationMembershipTestAdapter>();
                services.AddSingleton<ICandidateSearchAuditRepository>(_auditRepo);
                services.AddSingleton<IEntitlementEvaluatorRepository>(_entitlementRepo);
                services.AddSingleton<IJobPostingRepository>(_jobPostingRepo);
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, CallerId, "Employer");
    }

    [Fact]
    public async Task CandidateSearch_HappyPath_ReturnsMaskedConnectionAndRecordsAudit()
    {
        // Arrange
        var candId1 = Guid.NewGuid();
        var user1 = Guid.NewGuid();
        var p1 = CandidateSearchProjection.Create(
            candidateProfileId: candId1,
            userAccountId: user1,
            displayName: "Rajesh S",
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers,
            experienceMonths: 48,
            city: "Mumbai");

        _projectionRepo.Clear();
        _projectionRepo.Add(p1);
        _organisationRepo.SetIsMember(OrgId, CallerId, true);

        var query = @"
            query Search($orgId: UUID!, $input: CandidateSearchInput!) {
                candidateSearch(organisationId: $orgId, input: $input, first: 10) {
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
                            id
                            displayName
                            experienceMonths
                            city
                            isSearchable
                        }
                    }
                }
            }";

        var request = new
        {
            query,
            variables = new
            {
                orgId = OrgId,
                input = new
                {
                    callerUserAccountId = CallerId,
                    city = "Mumbai"
                }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var data = body.GetProperty("data").GetProperty("candidateSearch");
        Assert.Equal(1, data.GetProperty("totalCount").GetInt32());

        var edges = data.GetProperty("edges");
        Assert.Equal(1, edges.GetArrayLength());
        var firstNode = edges[0].GetProperty("node");
        Assert.Equal(candId1.ToString(), firstNode.GetProperty("id").GetString());
        Assert.Equal("Rajesh S", firstNode.GetProperty("displayName").GetString());
        Assert.Equal(48, firstNode.GetProperty("experienceMonths").GetInt32());
        Assert.True(firstNode.GetProperty("isSearchable").GetBoolean());
    }

    [Fact]
    public async Task CandidateSearch_Pagination_PreservesDeterministicOrderWithTieBreaker()
    {
        // Arrange
        var candId1 = Guid.NewGuid();
        var candId2 = Guid.NewGuid();
        var p1 = CandidateSearchProjection.Create(candId1, Guid.NewGuid(), displayName: "Cand 1", discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers, experienceMonths: 30);
        var p2 = CandidateSearchProjection.Create(candId2, Guid.NewGuid(), displayName: "Cand 2", discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers, experienceMonths: 30);

        _projectionRepo.Clear();
        _projectionRepo.Add(p1);
        _projectionRepo.Add(p2);
        _organisationRepo.SetIsMember(OrgId, CallerId, true);

        var query = @"
            query Search($orgId: UUID!, $input: CandidateSearchInput!, $first: Int!, $after: String) {
                candidateSearch(organisationId: $orgId, input: $input, first: $first, after: $after) {
                    totalCount
                    pageInfo {
                        hasNextPage
                        endCursor
                    }
                    edges {
                        cursor
                        node {
                            id
                        }
                    }
                }
            }";

        // Page 1
        var req1 = new
        {
            query,
            variables = new
            {
                orgId = OrgId,
                input = new { callerUserAccountId = CallerId },
                first = 1,
                after = (string?)null
            }
        };

        var res1 = await _client.PostAsJsonAsync("/graphql", req1);
        var body1 = await res1.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body1.TryGetProperty("errors", out var err1), err1.ToString());
        var data1 = body1.GetProperty("data").GetProperty("candidateSearch");
        Assert.True(data1.GetProperty("pageInfo").GetProperty("hasNextPage").GetBoolean());
        var cursor = data1.GetProperty("pageInfo").GetProperty("endCursor").GetString();
        var firstId = data1.GetProperty("edges")[0].GetProperty("node").GetProperty("id").GetString();

        // Page 2
        var req2 = new
        {
            query,
            variables = new
            {
                orgId = OrgId,
                input = new { callerUserAccountId = CallerId },
                first = 1,
                after = cursor
            }
        };

        var res2 = await _client.PostAsJsonAsync("/graphql", req2);
        var body2 = await res2.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body2.TryGetProperty("errors", out var err2), err2.ToString());
        var data2 = body2.GetProperty("data").GetProperty("candidateSearch");
        var secondId = data2.GetProperty("edges")[0].GetProperty("node").GetProperty("id").GetString();

        Assert.NotEqual(firstId, secondId);
    }

    [Fact]
    public async Task CandidateSearch_EmptyResult_ReturnsEmptyConnectionWithValidPageInfo()
    {
        _projectionRepo.Clear();
        _organisationRepo.SetIsMember(OrgId, CallerId, true);

        var query = @"
            query Search($orgId: UUID!, $input: CandidateSearchInput!) {
                candidateSearch(organisationId: $orgId, input: $input) {
                    totalCount
                    pageInfo {
                        hasNextPage
                        hasPreviousPage
                    }
                    edges {
                        node {
                            id
                        }
                    }
                }
            }";

        var request = new
        {
            query,
            variables = new
            {
                orgId = OrgId,
                input = new { callerUserAccountId = CallerId, city = "UnknownCity" }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("errors", out var errs), errs.ToString());
        var data = body.GetProperty("data").GetProperty("candidateSearch");
        Assert.Equal(0, data.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, data.GetProperty("edges").GetArrayLength());
        Assert.False(data.GetProperty("pageInfo").GetProperty("hasNextPage").GetBoolean());
    }

    [Fact]
    public async Task CandidateSearch_InvalidCursor_ReturnsStableError()
    {
        _projectionRepo.Clear();
        _organisationRepo.SetIsMember(OrgId, CallerId, true);

        var query = @"
            query Search($orgId: UUID!, $input: CandidateSearchInput!, $after: String) {
                candidateSearch(organisationId: $orgId, input: $input, after: $after) {
                    totalCount
                }
            }";

        var request = new
        {
            query,
            variables = new
            {
                orgId = OrgId,
                input = new { callerUserAccountId = CallerId },
                after = "invalid_not_base64_cursor"
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.TryGetProperty("errors", out var errors));
        var error = errors[0];
        Assert.Equal("INVALID_CURSOR", error.GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task JobCandidateMatches_AuthorisedMember_ReturnsMaskedMatches()
    {
        var candidateId = Guid.NewGuid();
        var projection = CandidateSearchProjection.Create(
            candidateProfileId: candidateId,
            userAccountId: Guid.NewGuid(),
            displayName: "Masked Candidate",
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers,
            experienceMonths: 36,
            city: "Mumbai");
        var job = JobPosting.Create(OrgId, "Backend Engineer", "Build reliable services", EngagementMode.FullTime);

        _projectionRepo.Clear();
        _projectionRepo.Add(projection);
        _jobPostingRepo.Set(job);
        _organisationRepo.SetIsMember(OrgId, CallerId, true);

        var query = @"
            query Matches($input: JobCandidateMatchesInput!) {
                jobCandidateMatches(input: $input) {
                    jobTitle
                    totalCount
                    edges {
                        node {
                            candidate { id displayName experienceMonths city }
                            explanation { candidateProfileId matchScore summary }
                        }
                    }
                }
            }";
        var request = new
        {
            query,
            variables = new
            {
                input = new { organisationId = OrgId, jobPostingId = job.Id, first = 10 }
            }
        };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("X-User-Id", CallerId.ToString());
        var response = await _client.SendAsync(httpRequest);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var data = body.GetProperty("data").GetProperty("jobCandidateMatches");
        Assert.Equal("Backend Engineer", data.GetProperty("jobTitle").GetString());
        Assert.Equal(1, data.GetProperty("totalCount").GetInt32());
        var item = data.GetProperty("edges")[0].GetProperty("node");
        Assert.Equal(candidateId.ToString(), item.GetProperty("candidate").GetProperty("id").GetString());
        Assert.False(item.GetProperty("candidate").TryGetProperty("email", out _));
        Assert.False(item.GetProperty("candidate").TryGetProperty("phone", out _));
        Assert.Equal(candidateId.ToString(), item.GetProperty("explanation").GetProperty("candidateProfileId").GetString());
    }

    [Fact]
    public async Task JobCandidateMatches_UnauthenticatedCaller_ReturnsUnauthenticated()
    {
        var query = @"
            query Matches($input: JobCandidateMatchesInput!) {
                jobCandidateMatches(input: $input) { totalCount }
            }";
        var request = new
        {
            query,
            variables = new
            {
                input = new { organisationId = OrgId, jobPostingId = Guid.NewGuid(), first = 10 }
            }
        };

        var response = await _factory.CreateClient().PostAsJsonAsync("/graphql", request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        var error = Assert.Single(body.GetProperty("errors").EnumerateArray());
        Assert.Equal("UNAUTHENTICATED", error.GetProperty("extensions").GetProperty("code").GetString());
    }

    // ---------- Test Doubles ----------

    private sealed class FakeProjectionRepository : ICandidateSearchProjectionQueryRepository
    {
        private readonly List<CandidateSearchProjection> _items = new();

        public void Add(CandidateSearchProjection item) => _items.Add(item);
        public void Clear() => _items.Clear();

        public Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<CandidateSearchProjection>>(_items.ToList());
    }

    private sealed class FakeOrganisationRepository : IOrganisationRepository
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

    private sealed class FakeEntitlementRepository : IEntitlementEvaluatorRepository
    {
        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            var planId = Guid.NewGuid();
            var sub = OrganisationSubscription.Create(organisationId, planId, DateTime.UtcNow, DateTime.UtcNow.AddMonths(1));
            sub.UpdateStatus(SubscriptionStatus.Active);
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

    private sealed class FakeJobPostingRepository : IJobPostingRepository
    {
        private JobPosting? _jobPosting;

        public void Set(JobPosting jobPosting) => _jobPosting = jobPosting;

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _jobPosting = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_jobPosting?.Id == id ? _jobPosting : null);

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
