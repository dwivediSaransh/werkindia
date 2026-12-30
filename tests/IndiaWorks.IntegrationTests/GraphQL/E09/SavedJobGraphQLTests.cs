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

public sealed class SavedJobGraphQLTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    private const string Save = """mutation($input:SaveJobInput!){saveJob(input:$input){success alreadySaved errorCode}}""";
    private const string Unsave = """mutation($input:UnsaveJobInput!){unsaveJob(input:$input){success wasSaved errorCode}}""";
    private const string List = """query($id:UUID!,$after:String){mySavedJobs(candidateProfileId:$id,after:$after){totalCount items{candidateProfileId jobPostingId}}}""";

    [Fact]
    public async Task SavedJobsArePrivateToCandidateAndConcurrentChangesAreIdempotent()
    {
        var ownerAccount = UserAccount.Create("Saved jobs fixture owner");
        var otherAccount = UserAccount.Create("Saved jobs fixture other candidate");
        var owner = CandidateProfile.Create(ownerAccount.Id);
        var other = CandidateProfile.Create(otherAccount.Id);
        var organisation = Organisation.Create("Saved jobs fixture employer");
        var job = JobPosting.Create(organisation.Id, "Driver", "Fixture posting", EngagementMode.FullTime, vacancyCount: 1);
        job.Submit();
        job.Publish();
        var draft = JobPosting.Create(organisation.Id, "Draft", "Fixture draft posting", EngagementMode.FullTime, vacancyCount: 1);
        await using (var seed = Context())
        {
            await seed.Database.MigrateAsync();
            seed.AddRange(ownerAccount, otherAccount, owner, other, organisation, job, draft);
            await seed.SaveChangesAsync();
        }

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString }));
            builder.ConfigureServices(services => services.AddScoped(_ => Context()));
        });
        using var candidate = factory.CreateClient();
        using var outsider = factory.CreateClient();
        using var employer = factory.CreateClient();
        using var anonymous = factory.CreateClient();
        candidate.SignIn(factory, ownerAccount.Id, "Candidate");
        outsider.SignIn(factory, otherAccount.Id, "Candidate");
        employer.SignIn(factory, ownerAccount.Id, "Employer");

        var ownerList = new { id = owner.Id };
        Assert.Equal("UNAUTHENTICATED", Error(await Query(anonymous, List, ownerList)));
        Assert.Equal("FORBIDDEN", Error(await Query(employer, List, ownerList)));

        // The existing website may pass its own account ID. The database stores the actual profile ID.
        var ownerInput = new { input = new { candidateProfileId = ownerAccount.Id, jobPostingId = job.Id } };
        var saved = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Query(candidate, Save, ownerInput)));
        var outcomes = saved.Select(result => Payload(result, "saveJob")).ToArray();
        Assert.All(outcomes, outcome => Assert.True(outcome.GetProperty("success").GetBoolean()));
        Assert.Single(outcomes, outcome => !outcome.GetProperty("alreadySaved").GetBoolean());

        var items = Payload(await Query(candidate, List, ownerList), "mySavedJobs").GetProperty("items");
        var item = Assert.Single(items.EnumerateArray());
        Assert.Equal(owner.Id, item.GetProperty("candidateProfileId").GetGuid());
        Assert.Equal(job.Id, item.GetProperty("jobPostingId").GetGuid());
        Assert.Equal("INVALID_CURSOR", Error(await Query(candidate, List, new { id = owner.Id, after = "-1" })));

        Assert.Equal(0, Payload(await Query(outsider, List, new { id = other.Id }), "mySavedJobs").GetProperty("totalCount").GetInt32());
        Assert.Equal("FORBIDDEN", Error(await Query(outsider, List, ownerList)));
        var ownerProfileInput = new { input = new { candidateProfileId = owner.Id, jobPostingId = job.Id } };
        Assert.Equal("FORBIDDEN", Payload(await Query(outsider, Save, ownerProfileInput), "saveJob").GetProperty("errorCode").GetString());
        Assert.Equal("FORBIDDEN", Payload(await Query(outsider, Unsave, ownerProfileInput), "unsaveJob").GetProperty("errorCode").GetString());
        var draftInput = new { input = new { candidateProfileId = owner.Id, jobPostingId = draft.Id } };
        Assert.Equal("NOT_FOUND", Payload(await Query(candidate, Save, draftInput), "saveJob").GetProperty("errorCode").GetString());

        var removed = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Query(candidate, Unsave, ownerProfileInput)));
        var removals = removed.Select(result => Payload(result, "unsaveJob")).ToArray();
        Assert.All(removals, outcome => Assert.True(outcome.GetProperty("success").GetBoolean()));
        Assert.Single(removals, outcome => outcome.GetProperty("wasSaved").GetBoolean());

        await using var verify = Context();
        Assert.Empty(await verify.Set<SavedJob>().ToListAsync());
        verify.Set<SavedJob>().Add(SavedJob.Create(owner.Id, Guid.NewGuid()));
        await Assert.ThrowsAsync<DbUpdateException>(() => verify.SaveChangesAsync());
    }

    private AppDbContext Context() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(database.ConnectionString).Options);

    private static async Task<JsonElement> Query(HttpClient client, string query, object variables)
    {
        using var response = await client.PostAsJsonAsync("/graphql", new { query, variables });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static JsonElement Payload(JsonElement result, string name)
    {
        Assert.False(result.TryGetProperty("errors", out var errors), errors.ValueKind == JsonValueKind.Undefined ? null : errors.ToString());
        return result.GetProperty("data").GetProperty(name);
    }

    private static string? Error(JsonElement result) =>
        result.TryGetProperty("errors", out var errors)
            ? errors[0].GetProperty("extensions").GetProperty("code").GetString()
            : null;
}
