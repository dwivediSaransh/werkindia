using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E07;

public sealed class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>, IClassFixture<SqlServerContainerFixture>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly FakeJobSearchProjectionRepository _projectionRepo = new();
    private readonly SqlServerContainerFixture _database;

    public ExposeGraphQLTests(WebApplicationFactory<Program> factory, SqlServerContainerFixture database)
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
                services.AddSingleton<IJobSearchProjectionRepository>(_projectionRepo);
                services.AddSingleton<IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository>(new PublishedJobDetailRepository());
            });
        });
        _client = _factory.CreateClient();
    }

    public async Task InitializeAsync() => await JobSearchTestDatabase.SeedAsync(_database, await _projectionRepo.GetAllAsync());

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task JobSearch_ReturnsSuccess_WithValidQuery()
    {
        var request = new
        {
            query = @"query {
                jobSearch(input: { query: ""Electrician"", first: 10 }) {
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
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("jobSearch", out var jobSearch));
        Assert.True(jobSearch.TryGetProperty("items", out var items));
        Assert.True(jobSearch.TryGetProperty("pageInfo", out var pageInfo));
        Assert.True(items.GetArrayLength() > 0);
    }

    [Fact]
    public async Task JobSearch_FilterByFresherFriendly_ReturnsMatchingJobs()
    {
        var request = new
        {
            query = @"query {
                jobSearch(input: { fresherFriendly: true, first: 10 }) {
                    items {
                        id
                        title
                        fresherFriendly
                    }
                    totalCount
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("jobSearch", out var jobSearch));
        Assert.True(jobSearch.TryGetProperty("items", out var items));
        foreach (var item in items.EnumerateArray())
        {
            Assert.True(item.GetProperty("fresherFriendly").GetBoolean());
        }
    }

    [Fact]
    public async Task JobSearch_FilterByWorkMode_ReturnsMatchingJobs()
    {
        var request = new
        {
            query = @"query {
                jobSearch(input: { workModes: [REMOTE], first: 10 }) {
                    items {
                        id
                        title
                        workMode
                    }
                    totalCount
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("jobSearch", out var jobSearch));
        Assert.True(jobSearch.TryGetProperty("items", out var items));
        foreach (var item in items.EnumerateArray())
        {
            Assert.Equal("REMOTE", item.GetProperty("workMode").GetString());
        }
    }

    [Fact]
    public async Task JobSearch_StablePagination_PreservesDeterministicOrder()
    {
        // Page 1
        var req1 = new
        {
            query = @"query {
                jobSearch(input: { sort: NEWEST }, first: 2) {
                    items {
                        id
                        title
                    }
                    edges { cursor node { id } }
                    pageInfo {
                        hasNextPage
                        endCursor
                    }
                }
            }"
        };

        var resp1 = await _client.PostAsJsonAsync("/graphql", req1);
        resp1.EnsureSuccessStatusCode();
        var content1 = await resp1.Content.ReadFromJsonAsync<JsonElement>();
        var page1Data = content1.GetProperty("data").GetProperty("jobSearch");
        var items1 = page1Data.GetProperty("items");
        Assert.Equal(2, items1.GetArrayLength());
        var firstPageIds = items1.EnumerateArray().Select(item => item.GetProperty("id").GetString()).ToArray();
        var cursor = page1Data.GetProperty("pageInfo").GetProperty("endCursor").GetString();
        Assert.NotNull(cursor);
        var edge = page1Data.GetProperty("edges")[1];
        Assert.Equal(cursor, edge.GetProperty("cursor").GetString());
        Assert.Equal(firstPageIds[1], edge.GetProperty("node").GetProperty("id").GetString());

        // Page 2
        var req2 = new
        {
            query = $@"query {{
                jobSearch(input: {{ sort: NEWEST, first: 1, after: ""{cursor}"" }}) {{
                    items {{
                        id
                        title
                    }}
                    pageInfo {{
                        hasNextPage
                        endCursor
                    }}
                }}
            }}"
        };

        var resp2 = await _client.PostAsJsonAsync("/graphql", req2);
        resp2.EnsureSuccessStatusCode();
        var content2 = await resp2.Content.ReadFromJsonAsync<JsonElement>();
        var page2Data = content2.GetProperty("data").GetProperty("jobSearch");
        var items2 = page2Data.GetProperty("items");
        Assert.Single(items2.EnumerateArray());
        var id2 = items2[0].GetProperty("id").GetString();

        // Id tie-breaker preserves order and ensures distinct rows across pages
        Assert.DoesNotContain(id2, firstPageIds);
        Assert.Equal("Trainee Welder Assistant", items2[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task JobSearch_EmptyResult_ReturnsValidPageInfo_NotError()
    {
        var request = new
        {
            query = @"query {
                jobSearch(input: { query: ""NonExistentKeywordXYZ999"", first: 10 }) {
                    items {
                        id
                    }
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

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("jobSearch", out var jobSearch));
        Assert.Equal(0, jobSearch.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, jobSearch.GetProperty("items").GetArrayLength());
        var pageInfo = jobSearch.GetProperty("pageInfo");
        Assert.False(pageInfo.GetProperty("hasNextPage").GetBoolean());
    }

    [Fact]
    public async Task JobSearchFacets_ReturnsFacetCounts()
    {
        var request = new
        {
            query = @"query {
                jobSearchFacets(input: { workModes: [REMOTE], fresherFriendly: true, first: 1 }) {
                    roles { key label count }
                    specialisations { key label count }
                    workModes { key label count selected }
                    engagementTypes { key label count }
                    educationLevels { key label count }
                    experience { key label count }
                    courses { key label count }
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("jobSearchFacets", out var facets));
        var workModes = facets.GetProperty("workModes").EnumerateArray().ToDictionary(bucket => bucket.GetProperty("key").GetString()!);
        Assert.Equal(2, workModes.Count);
        Assert.Equal(1, workModes["Remote"].GetProperty("count").GetInt32());
        Assert.True(workModes["Remote"].GetProperty("selected").GetBoolean());
        Assert.Equal(1, workModes["Onsite"].GetProperty("count").GetInt32());
        Assert.False(workModes["Onsite"].GetProperty("selected").GetBoolean());
        var engagement = Assert.Single(facets.GetProperty("engagementTypes").EnumerateArray());
        Assert.Equal("PartTime", engagement.GetProperty("key").GetString());
    }


    [Fact]
    public async Task JobSearchFacets_IncludeJobFamiliesAndWorkContexts()
    {
        var request = new
        {
            query = @"query {
                jobSearchFacets(input: { first: 1 }) {
                    jobFamilies { key label count }
                    workContexts { key label count }
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("jobSearchFacets", out var facets));

        var families = facets.GetProperty("jobFamilies").EnumerateArray()
            .ToDictionary(bucket => bucket.GetProperty("key").GetString()!);
        Assert.Equal(3, families.Count);
        Assert.Equal(1, families["11111111-2222-3333-4444-555555555501"].GetProperty("count").GetInt32());
        Assert.Equal(1, families["11111111-2222-3333-4444-555555555502"].GetProperty("count").GetInt32());
        Assert.Equal(1, families["11111111-2222-3333-4444-555555555503"].GetProperty("count").GetInt32());

        var contexts = facets.GetProperty("workContexts").EnumerateArray()
            .ToDictionary(bucket => bucket.GetProperty("key").GetString()!);
        Assert.Equal(2, contexts.Count);
        Assert.Equal(2, contexts["aaaaaaaa-0000-0000-0000-000000000001"].GetProperty("count").GetInt32());
        Assert.Equal(1, contexts["aaaaaaaa-0000-0000-0000-000000000002"].GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task JobSearch_FilterByJobFamilyAndWorkContext_ReturnsMatchingJobs()
    {
        var request = new
        {
            query = @"query {
                jobSearch(input: {
                    jobFamilyIds: [""11111111-2222-3333-4444-555555555501"", ""11111111-2222-3333-4444-555555555502""],
                    workContextIds: [""aaaaaaaa-0000-0000-0000-000000000001""],
                    first: 10
                }) {
                    totalCount
                    items { id title }
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out _));
        var page = content.GetProperty("data").GetProperty("jobSearch");
        Assert.Equal(2, page.GetProperty("totalCount").GetInt32());
        var titles = page.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("title").GetString())
            .ToArray();
        Assert.Contains("Senior Industrial Electrician", titles);
        Assert.Contains("Trainee Welder Assistant", titles);
    }

    [Fact]
    public async Task JobSearch_FilterByUnknownJobFamilyAndWorkContext_ReturnsEmptyPage()
    {
        var familyId = Guid.NewGuid();
        var workContextId = Guid.NewGuid();
        var request = new
        {
            query = @"query {
                jobSearch(input: {
                    jobFamilyIds: [""__FAMILY__""],
                    workContextIds: [""__CONTEXT__""],
                    first: 10
                }) {
                    totalCount
                    items { id }
                }
            }".Replace("__FAMILY__", familyId.ToString()).Replace("__CONTEXT__", workContextId.ToString())
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out _));
        var page = content.GetProperty("data").GetProperty("jobSearch");
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, page.GetProperty("items").GetArrayLength());
    }


    [Fact]
    public async Task JobSearch_ReturnsError_WhenValidationFails()
    {
        var request = new
        {
            query = @"query {
                jobSearch(input: { first: -1 }) {
                    totalCount
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("errors", out var errors));
        Assert.Equal("INVALID_FILTER", errors[0].GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task JobSearch_RejectsMalformedCursorBeforeQuerying()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new
        {
            query = "{ jobSearch(input: {}, after: \"not-base64!\") { totalCount } }"
        });
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_CURSOR", content.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task JobSearch_FiltersAndSortsByCoordinatesInSql()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new
        {
            query = "{ jobSearch(input: { sort: NEAREST, location: { latitude: 19.07, longitude: 72.87, radiusKm: 10 } }) { totalCount items { title } } }"
        });
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out _));
        var page = content.GetProperty("data").GetProperty("jobSearch");
        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
        Assert.Equal("Senior Industrial Electrician", page.GetProperty("items")[0].GetProperty("title").GetString());
    }

    [Fact]
    public async Task JobSearch_MonthlySalaryBoundsFilterOnlyRecordedMonthlyInrPay()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new
        {
            query = "{ jobSearch(input: { salary: { monthlyMin: 10000 } }) { items { title } } }"
        });
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out _));
        var items = content.GetProperty("data").GetProperty("jobSearch").GetProperty("items").EnumerateArray();
        var titles = items.Select(item => item.GetProperty("title").GetString()).ToArray();
        Assert.Contains("Senior Industrial Electrician", titles);
        Assert.DoesNotContain("Trainee Welder Assistant", titles);
    }

    [Fact]
    public async Task JobFeed_ReturnsSuccess_WithJobFeedEdges()
    {
        var request = new
        {
            query = @"query {
                jobFeed(first: 10) {
                    edges {
                        cursor
                        node {
                            id
                            title
                            organisationName
                        }
                        match {
                            status
                            score
                            reasons
                        }
                    }
                    pageInfo {
                        hasNextPage
                        endCursor
                    }
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("jobFeed", out var jobFeed));
        Assert.True(jobFeed.TryGetProperty("edges", out var edges));
        Assert.True(jobFeed.TryGetProperty("pageInfo", out var pageInfo));
    }

    [Fact]
    public async Task JobFeed_IncompleteProfile_ReturnsSafeFeed()
    {
        var request = new
        {
            query = @"query {
                jobFeed(first: 5) {
                    edges {
                        cursor
                        node {
                            id
                            title
                        }
                    }
                    pageInfo {
                        hasNextPage
                    }
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("jobFeed", out var jobFeed));
        Assert.True(jobFeed.TryGetProperty("edges", out var edges));
    }

    [Fact]
    public async Task JobDetail_ReturnsDetails_ForValidId()
    {
        var testId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var request = new
        {
            query = $@"query {{
                jobDetail(id: ""{testId}"") {{
                    id
                    title
                    organisationName
                    hasImmediateCall
                    hasWhatsAppContact
                    availableActions
                    publicShareUrl
                }}
            }}"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("jobDetail", out var jobDetail));
        Assert.Equal("Senior Industrial Electrician", jobDetail.GetProperty("title").GetString());
        Assert.Equal("Apex Power Tech", jobDetail.GetProperty("organisationName").GetString());
        Assert.True(jobDetail.GetProperty("hasImmediateCall").GetBoolean());
        Assert.True(jobDetail.GetProperty("hasWhatsAppContact").GetBoolean());
        var actions = jobDetail.GetProperty("availableActions").EnumerateArray().Select(a => a.GetString()).ToList();
        Assert.Contains("APPLY", actions);
        Assert.Contains("CALL", actions);
        var detailId = jobDetail.GetProperty("id").GetString();
        Assert.Equal($"/candidate/job/{testId}", jobDetail.GetProperty("publicShareUrl").GetString());
    }
}

internal sealed class FakeJobSearchProjectionRepository : IJobSearchProjectionRepository
{
    private readonly List<JobSearchProjection> _projections = new();

    public FakeJobSearchProjectionRepository()
    {
        var tiedPostedAt = DateTime.UtcNow.AddDays(-1);
        _projections.Add(JobSearchProjection.Create(
            jobPostingId: Guid.Parse("11111111-1111-1111-1111-111111111111"),
            organisationId: Guid.NewGuid(),
            organisationName: "Apex Power Tech",
            title: "Senior Industrial Electrician",
            engagementMode: EngagementMode.FullTime,
            workMode: WorkMode.Onsite,
jobFamilyId: Guid.Parse("11111111-2222-3333-4444-555555555501"),
            jobFamilyName: "Electrical",
            workContextId: Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"),
            workContextName: "Onsite",
            roleName: "Electrician",
            primaryCity: "Mumbai",
            primaryState: "Maharashtra",
            latitude: 19.0760m,
            longitude: 72.8777m,
            minSalary: 25000,
            maxSalary: 35000,
            payFrequency: PayFrequency.Monthly,
            minExperienceMonths: 24,
            maxExperienceMonths: 60,
            fresherFriendly: false,
            hasImmediateCall: true,
            hasWhatsAppContact: true,
            postedAt: tiedPostedAt
        ));

        _projections.Add(JobSearchProjection.Create(
            jobPostingId: Guid.Parse("22222222-2222-2222-2222-222222222222"),
            organisationId: Guid.NewGuid(),
            organisationName: "Bharat Infra Fab",
            title: "Trainee Welder Assistant",
            engagementMode: EngagementMode.FullTime,
            workMode: WorkMode.Onsite,
jobFamilyId: Guid.Parse("11111111-2222-3333-4444-555555555502"),
            jobFamilyName: "Manufacturing",
            workContextId: Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"),
            workContextName: "Onsite",
            roleName: "Welder",
            primaryCity: "Pune",
            primaryState: "Maharashtra",
            latitude: 18.5204m,
            longitude: 73.8567m,
            minSalary: 15000,
            maxSalary: 20000,
            payFrequency: PayFrequency.Weekly,
            minExperienceMonths: 0,
            maxExperienceMonths: 12,
            fresherFriendly: true,
            hasImmediateCall: false,
            hasWhatsAppContact: true,
            postedAt: tiedPostedAt
        ));

        _projections.Add(JobSearchProjection.Create(
            jobPostingId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
            organisationId: Guid.NewGuid(),
            organisationName: "Global Teleconnect",
            title: "Remote Customer Support Associate",
            engagementMode: EngagementMode.PartTime,
            workMode: WorkMode.Remote,
jobFamilyId: Guid.Parse("11111111-2222-3333-4444-555555555503"),
            jobFamilyName: "Customer Support",
            workContextId: Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002"),
            workContextName: "Remote",
            roleName: "Telecaller",
            primaryCity: "Bengaluru",
            primaryState: "Karnataka",
            latitude: 12.9716m,
            longitude: 77.5946m,
            minSalary: 12000,
            maxSalary: 18000,
            minExperienceMonths: 0,
            maxExperienceMonths: 24,
            fresherFriendly: true,
            hasImmediateCall: false,
            hasWhatsAppContact: false,
            postedAt: DateTime.UtcNow
        ));
    }

    public Task<JobSearchProjection?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_projections.FirstOrDefault(p => p.JobPostingId == jobPostingId));
    }

    public Task<JobSearchProjection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_projections.FirstOrDefault(p => p.Id == id || p.JobPostingId == id));
    }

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
    {
        return Task.FromResult<IReadOnlyList<JobSearchProjection>>(_projections.ToList());
    }

    public Task TruncateAllAsync(CancellationToken cancellationToken = default)
    {
        _projections.Clear();
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

internal static class JobSearchTestDatabase
{
    public static AppDbContext CreateContext(SqlServerContainerFixture database) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(database.ConnectionString).Options);

    public static async Task SeedAsync(SqlServerContainerFixture database, IReadOnlyList<JobSearchProjection> projections)
    {
        await using var db = CreateContext(database);
        await db.Database.MigrateAsync();
        if (await db.JobSearchProjections.AnyAsync()) return;

        foreach (var group in projections.GroupBy(projection => projection.OrganisationId))
        {
            var org = Organisation.Create(group.First().OrganisationName);
            typeof(Organisation).GetProperty(nameof(Organisation.Id))!.SetValue(org, group.Key);
            db.Organisations.Add(org);
            foreach (var projection in group)
            {
                var job = JobPosting.Create(org.Id, projection.Title, "Fixture job description", projection.EngagementMode);
                typeof(JobPosting).GetProperty(nameof(JobPosting.Id))!.SetValue(job, projection.JobPostingId);
                job.Submit();
                job.Publish();
                db.JobPostings.Add(job);
                db.JobSearchProjections.Add(projection);
            }
        }
        await db.SaveChangesAsync();
    }
}

internal sealed class PublishedJobDetailRepository : IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository
{
    private readonly JobPosting job;
    public PublishedJobDetailRepository()
    {
        job = JobPosting.Create(Guid.NewGuid(), "Senior Industrial Electrician", "Install and maintain industrial electrical systems.", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))!.SetValue(job, Guid.Parse("11111111-1111-1111-1111-111111111111"));
        job.Submit();
        job.Publish();
    }
    public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == job.Id ? job : null);
    public Task AddAsync(JobPosting value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
