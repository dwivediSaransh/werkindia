using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.IntegrationTests.GraphQL.E07;
public sealed class JobSeekerDetailTests
{
    [Theory]
    [InlineData("Published", true)]
    [InlineData("Draft", false)]
    [InlineData("Paused", false)]
    [InlineData("Closed", false)]
    [InlineData("Expired", false)]
    public async Task PublicDetailReturnsCompleteDescriptionAndCanonicalIdentityOnlyForOpenJobs(string state, bool available)
    {
        var full = new string('x', 450) + " Complete role responsibilities.";
        var job = JobPosting.Create(Guid.NewGuid(), "Synthetic driver", full, EngagementMode.FullTime, 3, expiresAt: state == "Expired" ? DateTime.UtcNow.AddDays(-1) : DateTime.UtcNow.AddDays(7));
        if (state != "Draft") { job.Submit(); job.Publish(); }
        if (state == "Paused") job.Pause();
        if (state == "Closed") job.Close();
        var projection = JobSearchProjection.Create(job.Id, job.OrganisationId, "Synthetic employer", job.Title, EngagementMode.FullTime, WorkMode.Onsite, descriptionSnippet: "Short search snippet", minSalary: 22000, maxSalary: 28000, payFrequency: PayFrequency.Monthly);
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string,string?> { ["ConnectionStrings:IndiaWorksDb"] = "Server=lpc:localhost;Database=IndiaWorks_Unused_DetailTests;Integrated Security=True;TrustServerCertificate=True" }));
            builder.ConfigureServices(services => { services.AddSingleton<IJobPostingRepository>(new JobStore(job)); services.AddSingleton<IJobSearchProjectionRepository>(new ProjectionStore(projection)); });
        });
        using var client = factory.CreateClient();
        foreach (var id in new[] { job.Id, projection.Id })
        {
            var response = await client.PostAsJsonAsync("/graphql", new { query = "query($id:UUID!){jobDetail(id:$id){jobPostingId description publicShareUrl payFrequency vacancyCount}}", variables = new { id } });
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(json.TryGetProperty("errors", out _), "Detail query must validate against the real schema.");
            var detail = json.GetProperty("data").GetProperty("jobDetail");
            if (!available) { Assert.Equal(JsonValueKind.Null, detail.ValueKind); continue; }
            Assert.Equal(job.Id.ToString(), detail.GetProperty("jobPostingId").GetString());
            Assert.Equal(full, detail.GetProperty("description").GetString());
            Assert.Equal("/candidate/job/" + job.Id, detail.GetProperty("publicShareUrl").GetString());
            Assert.Equal("Monthly", detail.GetProperty("payFrequency").GetString());
            Assert.Equal(3, detail.GetProperty("vacancyCount").GetInt32());
        }
        var missing = await client.PostAsJsonAsync("/graphql", new { query = "query($id:UUID!){jobDetail(id:$id){jobPostingId}}", variables = new { id = Guid.NewGuid() } });
        var absent = await missing.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, absent.GetProperty("data").GetProperty("jobDetail").ValueKind);
    }
    private sealed class JobStore(JobPosting job) : IJobPostingRepository
    {
        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<JobPosting?>(id == job.Id ? job : null);
        public Task AddAsync(JobPosting value, CancellationToken ct = default) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
    private sealed class ProjectionStore(JobSearchProjection projection) : IJobSearchProjectionRepository
    {
        public Task<JobSearchProjection?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<JobSearchProjection?>(id == projection.Id ? projection : null);
        public Task<JobSearchProjection?> GetByJobPostingIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<JobSearchProjection?>(id == projection.JobPostingId ? projection : null);
        public Task UpsertAsync(JobSearchProjection value, CancellationToken ct = default) => throw new NotSupportedException();
        public Task DeleteByJobPostingIdAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<JobSearchProjection>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobSearchProjection>>([projection]);
        public Task TruncateAllAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
