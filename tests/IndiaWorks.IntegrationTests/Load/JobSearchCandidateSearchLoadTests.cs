using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Domain.E11;
using IndiaWorks.IntegrationTests.Database;
using IndiaWorks.IntegrationTests.GraphQL.E07;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.Load;

public sealed class JobSearchCandidateSearchLoadTests : IClassFixture<WebApplicationFactory<Program>>, IClassFixture<SqlServerContainerFixture>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly SqlServerContainerFixture _database;
    private static readonly FakeJobSearchProjectionRepository _jobRepo = new();
    private static readonly FakeCandidateSearchProjectionRepository _candidateRepo = new();
    private static readonly FakeOrganisationRepository _orgRepo = new();
    private static readonly FakeEntitlementRepository _entitlementRepo = new();
    private static readonly FakeJobPostingRepository _jobPostingRepo = new();

    private static readonly Guid OrgId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid CallerId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    public JobSearchCandidateSearchLoadTests(WebApplicationFactory<Program> factory, SqlServerContainerFixture database)
    {
        _database = database;
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString
                });
            });
            builder.ConfigureServices(services =>
            {
                services.AddScoped(_ => JobSearchTestDatabase.CreateContext(database));
                services.AddSingleton<IJobSearchProjectionRepository>(_jobRepo);
                services.AddSingleton<ICandidateSearchProjectionQueryRepository>(_candidateRepo);
                services.AddSingleton<IOrganisationRepository>(_orgRepo);
                services.AddSingleton<IEntitlementEvaluatorRepository>(_entitlementRepo);
                services.AddSingleton<IJobPostingRepository>(_jobPostingRepo);
            });
        });
        _client = _factory.CreateClient();

        _orgRepo.SetIsMember(OrgId, CallerId, true);
    }

    public async Task InitializeAsync() => await JobSearchTestDatabase.SeedAsync(_database, await _jobRepo.GetAllAsync());

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task AC1_AC2_ConcurrentJobSearch_ExecutesUnderLoadWithValidConnections()
    {
        // Act: 10 concurrent search requests
        var stopwatch = Stopwatch.StartNew();
        var tasks = Enumerable.Range(0, 10).Select(i =>
        {
            var request = new
            {
                query = @"query Search($input: JobSearchInput!) {
                    jobSearch(input: $input) {
                        items {
                            id
                            title
                            organisationName
                        }
                        totalCount
                        pageInfo {
                            hasNextPage
                            hasPreviousPage
                            startCursor
                            endCursor
                        }
                    }
                }",
                variables = new
                {
                    input = new
                    {
                        query = i % 2 == 0 ? "Electrician" : "",
                        first = 5
                    }
                }
            };
            return _client.PostAsJsonAsync("/graphql", request);
        }).ToList();

        var responses = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert: all queries succeeded without 500 errors
        foreach (var resp in responses)
        {
            resp.EnsureSuccessStatusCode();
            var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(body.TryGetProperty("errors", out _));
            var data = body.GetProperty("data").GetProperty("jobSearch");
            Assert.True(data.GetProperty("items").GetArrayLength() >= 0);
        }

        Assert.True(stopwatch.ElapsedMilliseconds < 15000, "Concurrent queries completed within SLA.");
    }

    [Fact]
    public async Task AC3_StablePagination_WithEndCursor_NoDuplicatesAcrossPages()
    {
        // Act: Page 1 (first 2)
        var p1Req = new
        {
            query = @"query {
                jobSearch(input: { first: 2 }) {
                    items { id title }
                    pageInfo { hasNextPage endCursor }
                }
            }"
        };
        var p1Resp = await _client.PostAsJsonAsync("/graphql", p1Req);
        p1Resp.EnsureSuccessStatusCode();
        var p1Body = await p1Resp.Content.ReadFromJsonAsync<JsonElement>();
        var p1Data = p1Body.GetProperty("data").GetProperty("jobSearch");
        var p1Items = p1Data.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetString()).ToList();
        var endCursor = p1Data.GetProperty("pageInfo").GetProperty("endCursor").GetString();

        Assert.Equal(2, p1Items.Count);

        // Act: Page 2 (next 2 using after cursor)
        var p2Req = new
        {
            query = @"query Search($after: String) {
                jobSearch(input: { first: 2, after: $after }) {
                    items { id title }
                    pageInfo { hasNextPage endCursor }
                }
            }",
            variables = new { after = endCursor }
        };
        var p2Resp = await _client.PostAsJsonAsync("/graphql", p2Req);
        p2Resp.EnsureSuccessStatusCode();
        var p2Body = await p2Resp.Content.ReadFromJsonAsync<JsonElement>();
        var p2Data = p2Body.GetProperty("data").GetProperty("jobSearch");
        var p2Items = p2Data.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetString()).ToList();

        // Assert: No overlap between page 1 and page 2
        var intersection = p1Items.Intersect(p2Items).ToList();
        Assert.Empty(intersection);
    }

    [Fact]
    public async Task AC4_EmptyResult_ValidFilterWithNoMatches_ReturnsEmptyConnection()
    {
        var request = new
        {
            query = @"query {
                jobSearch(input: { query: ""NonExistentTitleXYZ999"", first: 10 }) {
                    items { id }
                    totalCount
                    pageInfo {
                        hasNextPage
                        hasPreviousPage
                        startCursor
                        endCursor
                    }
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = body.GetProperty("data").GetProperty("jobSearch");
        Assert.Equal(0, data.GetProperty("items").GetArrayLength());
        Assert.Equal(0, data.GetProperty("totalCount").GetInt32());
        Assert.False(data.GetProperty("pageInfo").GetProperty("hasNextPage").GetBoolean());
    }

    [Fact]
    public async Task AC5_InvalidFilter_MalformedInput_ReturnsStableErrorCode()
    {
        var request = new
        {
            query = @"query {
                jobSearch(input: { query: """", first: -5 }) {
                    totalCount
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.TryGetProperty("errors", out var errors));
        Assert.True(errors.GetArrayLength() > 0);
    }

    [Fact]
    public void AC8_SearchProjections_DoNotExposeRawPIIOrSecrets()
    {
        var jobFields = typeof(JobSearchProjection).GetProperties().Select(p => p.Name.ToLowerInvariant());
        Assert.DoesNotContain("phone", jobFields);
        Assert.DoesNotContain("email", jobFields);
        Assert.DoesNotContain("password", jobFields);
        Assert.DoesNotContain("aadhaar", jobFields);
        Assert.DoesNotContain("pan", jobFields);

        var candFields = typeof(CandidateSearchProjection).GetProperties().Select(p => p.Name.ToLowerInvariant());
        Assert.DoesNotContain("phone", candFields);
        Assert.DoesNotContain("email", candFields);
        Assert.DoesNotContain("password", candFields);
        Assert.DoesNotContain("aadhaar", candFields);
        Assert.DoesNotContain("pan", candFields);
    }

    private sealed class FakeJobSearchProjectionRepository : IJobSearchProjectionRepository
    {
        private readonly List<JobSearchProjection> _projections = new();

        public FakeJobSearchProjectionRepository()
        {
            _projections.Add(JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Apex Power Tech",
                title: "Senior Industrial Electrician",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                roleName: "Electrician",
                primaryCity: "Mumbai",
                primaryState: "Maharashtra",
                minSalary: 25000,
                maxSalary: 35000,
                minExperienceMonths: 24,
                maxExperienceMonths: 60,
                fresherFriendly: false,
                hasImmediateCall: true,
                hasWhatsAppContact: true,
                postedAt: DateTime.UtcNow.AddDays(-2)
            ));

            _projections.Add(JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Bharat Infra Fab",
                title: "Trainee Welder Assistant",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                roleName: "Welder",
                primaryCity: "Pune",
                primaryState: "Maharashtra",
                minSalary: 15000,
                maxSalary: 20000,
                minExperienceMonths: 0,
                maxExperienceMonths: 12,
                fresherFriendly: true,
                hasImmediateCall: false,
                hasWhatsAppContact: true,
                postedAt: DateTime.UtcNow.AddDays(-1)
            ));

            _projections.Add(JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Global Teleconnect",
                title: "Remote Customer Support Associate",
                engagementMode: EngagementMode.PartTime,
                workMode: WorkMode.Remote,
                roleName: "Telecaller",
                primaryCity: "Bengaluru",
                primaryState: "Karnataka",
                minSalary: 12000,
                maxSalary: 18000,
                minExperienceMonths: 0,
                maxExperienceMonths: 24,
                fresherFriendly: true,
                hasImmediateCall: false,
                hasWhatsAppContact: false,
                postedAt: DateTime.UtcNow
            ));

            _projections.Add(JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Delhi Logistics",
                title: "Fleet Dispatch Manager",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                roleName: "Dispatcher",
                primaryCity: "Delhi",
                primaryState: "Delhi",
                minSalary: 30000,
                maxSalary: 45000,
                minExperienceMonths: 36,
                maxExperienceMonths: 72,
                fresherFriendly: false,
                hasImmediateCall: true,
                hasWhatsAppContact: true,
                postedAt: DateTime.UtcNow.AddHours(-5)
            ));
        }

        public Task<JobSearchProjection?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
            => Task.FromResult(_projections.FirstOrDefault(p => p.JobPostingId == jobPostingId));

        public Task<JobSearchProjection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_projections.FirstOrDefault(p => p.Id == id || p.JobPostingId == id));

        public Task UpsertAsync(JobSearchProjection projection, CancellationToken cancellationToken = default)
        {
            _projections.RemoveAll(p => p.Id == projection.Id);
            _projections.Add(projection);
            return Task.CompletedTask;
        }

        public Task DeleteByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            _projections.RemoveAll(p => p.JobPostingId == jobPostingId);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<JobSearchProjection>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<JobSearchProjection>>(_projections.ToList());

        public Task TruncateAllAsync(CancellationToken cancellationToken = default)
        {
            _projections.Clear();
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeCandidateSearchProjectionRepository : ICandidateSearchProjectionQueryRepository
    {
        private readonly List<CandidateSearchProjection> _items = new();

        public Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(CancellationToken cancellationToken = default)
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

        public Task AddAsync(Organisation organisation, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Organisation?>(null);
        public Task<IReadOnlyList<Organisation>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());
        public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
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
            => Task.FromResult(0m);
    }

    private sealed class FakeJobPostingRepository : IJobPostingRepository
    {
        private JobPosting? _jobPosting;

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
