using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E09;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.IntegrationTests.GraphQL.E09;

public sealed class PublicJobShareFlowTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task PublishedPublicLinksPreserveTheirCodeAndUseTheApprovedMobileWebOrigin()
    {
        var org = Organisation.Create("Public jobs fixture employer");
        var account = UserAccount.Create("Public jobs fixture candidate");
        var otherAccount = UserAccount.Create("Public jobs second fixture candidate");
        var profile = CandidateProfile.Create(account.Id);
        var otherProfile = CandidateProfile.Create(otherAccount.Id);
        var job = JobPosting.Create(org.Id, "Delivery driver", "Published fixture", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        var newJob = JobPosting.Create(org.Id, "Domestic helper", "Second published fixture", EngagementMode.FullTime);
        newJob.Submit();
        newJob.Publish();
        var draft = JobPosting.Create(org.Id, "Unpublished listing", "Draft fixture", EngagementMode.FullTime);
        await using (var seed = Context())
        {
            await seed.Database.MigrateAsync();
            seed.AddRange(org, account, otherAccount, profile, otherProfile, job, draft, newJob,
                JobPublicLink.Create(job.Id, "DRIVER01", "delivery-driver"), JobPublicLink.Create(draft.Id, "DRAFT01"));
            await seed.SaveChangesAsync();
        }

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString }));
            builder.ConfigureServices(services => services.AddScoped(_ => Context()));
        });
        using var visitor = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var candidate = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        candidate.SignIn(factory, account.Id, "Candidate");

        var publicJob = Payload(await Resolve(visitor, "DRIVER01"), "publicJob");
        Assert.Equal(job.Id, publicJob.GetProperty("jobPostingId").GetGuid());
        Assert.Equal("https://jobleu.com/j/DRIVER01/delivery-driver", publicJob.GetProperty("canonicalUrl").GetString());
        var draftJob = Payload(await Resolve(visitor, "DRAFT01"), "publicJob");
        Assert.False(draftJob.GetProperty("success").GetBoolean());
        Assert.Equal(JsonValueKind.Null, draftJob.GetProperty("title").ValueKind);
        Assert.False(Payload(await Share(candidate, draft.Id, null), "createJobShareLink").GetProperty("success").GetBoolean());

        Assert.Equal("UNAUTHENTICATED", (await Share(visitor, job.Id, profile.Id))
            .GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());
        var denied = Payload(await Share(candidate, job.Id, otherProfile.Id), "createJobShareLink");
        Assert.Equal("FORBIDDEN", denied.GetProperty("errorCode").GetString());

        var attributed = Payload(await Share(candidate, job.Id, profile.Id), "createJobShareLink");
        Assert.True(attributed.GetProperty("success").GetBoolean());
        var shareId = attributed.GetProperty("shareLinkId").GetGuid();
        var url = $"https://jobleu.com/j/DRIVER01/delivery-driver?s={shareId:N}";
        Assert.Equal(url, attributed.GetProperty("shareUrl").GetString());

        using var redirect = await visitor.GetAsync($"/api/public/job-links/DRIVER01?s={shareId:N}");
        Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
        Assert.Equal(url, redirect.Headers.Location?.AbsoluteUri);
        Assert.True(redirect.Headers.CacheControl?.NoStore);

        var issued = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Share(candidate, newJob.Id, null)));
        Assert.All(issued, item => Assert.True(Payload(item, "createJobShareLink").GetProperty("success").GetBoolean()));

        await using (var verify = Context())
        {
            Assert.Equal(1, await verify.Set<JobPublicLink>().CountAsync(x => x.JobPostingId == newJob.Id));
            Assert.Equal(3, await verify.Set<JobShareLink>().CountAsync(x => x.JobPostingId == newJob.Id && x.CandidateProfileId == null));
            var saved = await verify.Set<JobShareLink>().SingleAsync(x => x.Id == shareId);
            Assert.Equal(profile.Id, saved.CandidateProfileId);
            saved.Revoke();
            await verify.SaveChangesAsync();
        }

        using var revoked = await visitor.GetAsync($"/api/public/job-links/DRIVER01?s={shareId:N}");
        Assert.Equal(HttpStatusCode.Gone, revoked.StatusCode);
        using var invalid = await visitor.GetAsync("/api/public/job-links/DRIVER01?s=invalid");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    private AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(database.ConnectionString).Options);

    private static Task<JsonElement> Resolve(HttpClient client, string code) => GraphQL(client,
        "query($code:String!){publicJob(publicCode:$code){success jobPostingId title canonicalUrl errorCode}}", new { code });

    private static Task<JsonElement> Share(HttpClient client, Guid jobPostingId, Guid? candidateProfileId) => GraphQL(client,
        "mutation($input:CreateJobShareLinkInput!){createJobShareLink(input:$input){success shareLinkId shareUrl errorCode}}",
        new { input = new { jobPostingId, candidateProfileId, channel = "WHATSAPP" } });

    private static JsonElement Payload(JsonElement response, string name)
    {
        Assert.False(response.TryGetProperty("errors", out var errors),
            errors.ValueKind == JsonValueKind.Undefined ? null : errors.ToString());
        return response.GetProperty("data").GetProperty(name);
    }

    private static async Task<JsonElement> GraphQL(HttpClient client, string query, object variables)
    {
        using var response = await client.PostAsJsonAsync("/graphql", new { query, variables });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
