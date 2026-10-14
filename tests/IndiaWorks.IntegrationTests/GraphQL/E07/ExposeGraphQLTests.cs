using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E07.Implement;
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
                jobSearch(input: { query: ""Software Engineer"", first: 10 }) {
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
    public async Task JobDetail_ReturnsDetails_ForValidId()
    {
        var testId = Guid.NewGuid();
        var request = new
        {
            query = $@"query {{
                jobDetail(id: ""{testId}"") {{
                    id
                    title
                    organisationName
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
    }
}

internal sealed class FakeJobSearchProjectionRepository : IJobSearchProjectionRepository
{
    private readonly List<JobSearchProjection> _projections = new();

    public Task<JobSearchProjection?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_projections.FirstOrDefault(p => p.JobPostingId == jobPostingId));
    }

    public Task<JobSearchProjection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_projections.FirstOrDefault(p => p.Id == id));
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