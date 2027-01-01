using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E13.MarketplaceReport;
using IndiaWorks.Domain.E05;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E13;

public sealed class ImplementGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private static readonly Guid ExistingJobId = Guid.Parse("11111111-2222-3333-4444-555555555555");

    public ImplementGraphQLTests(WebApplicationFactory<Program> factory)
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
                services.AddSingleton<FakeJobPostingRepository>();
                services.AddSingleton<IMarketplaceReportStore, TestMarketplaceReportStore>();
                services.AddScoped<IJobPostingRepository>(sp => sp.GetRequiredService<FakeJobPostingRepository>());
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, Guid.Parse("88888888-2222-3333-4444-555555555555"), "Candidate");
    }

    [Fact]
    public async Task ReportMarketplaceTarget_ValidJobPosting_ReturnsSubmittedResult()
    {
        var request = new
        {
            query = @"mutation ReportTarget($input: ReportMarketplaceInput!) {
                reportMarketplaceTarget(input: $input) {
                    id
                    status
                }
            }",
            variables = new
            {
                input = new
                {
                    targetType = "JobPosting",
                    targetId = ExistingJobId.ToString(),
                    reasonCode = "FRAUD",
                    details = "Recruiter demanding upfront payment for interview."
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.TryGetProperty("errors", out _), "Expected no GraphQL errors");
        Assert.True(json.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("reportMarketplaceTarget", out var reportResult));

        var id = reportResult.GetProperty("id").GetString();
        var status = reportResult.GetProperty("status").GetString();

        Assert.False(string.IsNullOrWhiteSpace(id));
        Assert.Equal("SUBMITTED", status);
    }

    [Fact]
    public async Task ReportJob_ValidJobPosting_ReturnsSubmittedResult()
    {
        var request = new
        {
            query = @"mutation ReportSpecificJob($input: ReportJobInput!) {
                reportJob(input: $input) {
                    id
                    status
                }
            }",
            variables = new
            {
                input = new
                {
                    jobPostingId = ExistingJobId.ToString(),
                    reasonCode = "SPAM",
                    details = "Duplicate spam job post."
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.TryGetProperty("errors", out _), "Expected no GraphQL errors");
        Assert.True(json.TryGetProperty("data", out var data));
        Assert.True(data.TryGetProperty("reportJob", out var reportResult));

        var id = reportResult.GetProperty("id").GetString();
        var status = reportResult.GetProperty("status").GetString();

        Assert.False(string.IsNullOrWhiteSpace(id));
        Assert.Equal("SUBMITTED", status);
    }

    [Fact]
    public async Task ReportMarketplaceTarget_MissingReasonCode_ReturnsValidationFailed()
    {
        var request = new
        {
            query = @"mutation ReportTarget($input: ReportMarketplaceInput!) {
                reportMarketplaceTarget(input: $input) {
                    id
                    status
                }
            }",
            variables = new
            {
                input = new
                {
                    targetType = "JobPosting",
                    targetId = ExistingJobId.ToString(),
                    reasonCode = "",
                    details = "Missing reason code"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("errors", out var errors));
        var error = errors.EnumerateArray().First();
        var code = error.GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("VALIDATION_FAILED", code);
    }

    [Fact]
    public async Task ReportMarketplaceTarget_NonExistentJob_ReturnsTargetNotFound()
    {
        var nonExistentJobId = Guid.NewGuid().ToString();
        var request = new
        {
            query = @"mutation ReportTarget($input: ReportMarketplaceInput!) {
                reportMarketplaceTarget(input: $input) {
                    id
                    status
                }
            }",
            variables = new
            {
                input = new
                {
                    targetType = "JobPosting",
                    targetId = nonExistentJobId,
                    reasonCode = "SCAM",
                    details = "Fake job."
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("errors", out var errors));
        var error = errors.EnumerateArray().First();
        var code = error.GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("TARGET_NOT_FOUND", code);
    }

    [Fact]
    public async Task ReportMarketplaceTarget_UnsupportedTargetType_ReturnsValidationFailed()
    {
        var request = new
        {
            query = @"mutation ReportTarget($input: ReportMarketplaceInput!) {
                reportMarketplaceTarget(input: $input) {
                    id
                    status
                }
            }",
            variables = new
            {
                input = new
                {
                    targetType = "UNSUPPORTED_TYPE_XYZ",
                    targetId = "12345",
                    reasonCode = "SPAM",
                    details = "Testing invalid type."
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.TryGetProperty("errors", out var errors));
        var error = errors.EnumerateArray().First();
        var code = error.GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("VALIDATION_FAILED", code);
    }

    [Fact]
    public async Task ReportMarketplaceTarget_AndReportJob_SharePerActorRateLimit()
    {
        var rateLimitedActor = Guid.Parse("99999999-9999-9999-9999-999999999999");
        using var client = _factory.CreateClient();
        client.SignIn(_factory, rateLimitedActor, "Candidate");

        const string query = @"
            mutation ReportTarget($input: ReportMarketplaceInput!) {
                reportMarketplaceTarget(input: $input) {
                    id
                    status
                }
            }";

        for (var attempt = 1; attempt <= 10; attempt++)
        {
            using var response = await client.PostAsJsonAsync("/graphql", new
            {
                query,
                variables = new
                {
                    input = new
                    {
                        targetType = "JobPosting",
                        targetId = ExistingJobId.ToString(),
                        reasonCode = "FRAUD",
                        details = $"Rate limit probe {attempt}."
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
                    targetType = "JobPosting",
                    targetId = ExistingJobId.ToString(),
                    reasonCode = "FRAUD",
                    details = "Rate limit probe 11."
                }
            }
        });
        throttledResponse.EnsureSuccessStatusCode();

        var throttled = await throttledResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(throttled.TryGetProperty("errors", out var errors));
        Assert.Equal("RATE_LIMITED", errors[0].GetProperty("extensions").GetProperty("code").GetString());

        using var throttledJobResponse = await client.PostAsJsonAsync("/graphql", new
        {
            query = """
                mutation ReportSpecificJob($input: ReportJobInput!) {
                    reportJob(input: $input) { id status }
                }
                """,
            variables = new
            {
                input = new
                {
                    jobPostingId = ExistingJobId.ToString(),
                    reasonCode = "SPAM",
                    details = "The job report also uses the actor's report quota."
                }
            }
        });
        throttledJobResponse.EnsureSuccessStatusCode();

        var throttledJob = await throttledJobResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(throttledJob.TryGetProperty("errors", out var jobErrors));
        Assert.Equal("RATE_LIMITED", jobErrors[0].GetProperty("extensions").GetProperty("code").GetString());

        var store = _factory.Services.GetRequiredService<IMarketplaceReportStore>();
        var reports = await store.GetReportsByTargetAsync("JobPosting", ExistingJobId.ToString());
        Assert.Equal(10, reports.Count);
    }

    private sealed class FakeJobPostingRepository : IJobPostingRepository
    {
        private readonly Dictionary<Guid, JobPosting> _jobs = new();

        public FakeJobPostingRepository()
        {
            var orgId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            var job = JobPosting.Create(
                organisationId: orgId,
                title: "Software Engineer",
                description: "Backend developer role",
                engagementMode: EngagementMode.FullTime,
                vacancyCount: 2,
                urgency: Urgency.Normal,
                expiresAt: DateTime.UtcNow.AddDays(30));

            // Set the Id of the job to ExistingJobId via reflection if necessary, or store by ID
            typeof(JobPosting).GetProperty("Id")?.SetValue(job, ExistingJobId);
            _jobs[ExistingJobId] = job;
        }

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _jobs[jobPosting.Id] = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _jobs.TryGetValue(id, out var job);
            return Task.FromResult(job);
        }

        public Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<JobPosting>>(_jobs.Values.ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
