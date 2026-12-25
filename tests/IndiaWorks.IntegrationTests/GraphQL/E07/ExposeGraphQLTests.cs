using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E07;

public sealed class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly FakeJobSearchProjectionRepository _projectionRepo = new();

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
                services.AddSingleton<IJobSearchProjectionRepository>(_projectionRepo);
                services.AddSingleton<IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository>(new PublishedJobDetailRepository());
            });
        });
        _client = _factory.CreateClient();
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
                jobSearch(input: { first: 1 }) {
                    items {
                        id
                        title
                    }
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
        Assert.Single(items1.EnumerateArray());
        var id1 = items1[0].GetProperty("id").GetString();
        var cursor = page1Data.GetProperty("pageInfo").GetProperty("endCursor").GetString();
        Assert.NotNull(cursor);

        // Page 2
        var req2 = new
        {
            query = $@"query {{
                jobSearch(input: {{ first: 1, after: ""{cursor}"" }}) {{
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
        Assert.NotEqual(id1, id2);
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
                jobSearchFacets(input: { first: 20 }) {
                    roles { key label count }
                    specialisations { key label count }
                    workModes { key label count }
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
        Assert.Equal(JsonValueKind.Object, facets.ValueKind);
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
        Assert.True(errors.GetArrayLength() > 0);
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
        _projections.Add(JobSearchProjection.Create(
            jobPostingId: Guid.Parse("11111111-1111-1111-1111-111111111111"),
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
            jobPostingId: Guid.Parse("22222222-2222-2222-2222-222222222222"),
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
            jobPostingId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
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
