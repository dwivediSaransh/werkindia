using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E13;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.IntegrationTests.GraphQL.E10;

public sealed class ApplicantUnlockFlowTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    private const string Read = """
        query ApplicantUnlockAccess($jobPostingId: UUID!, $candidateProfileId: UUID!) {
          jobApplicantAccess(jobPostingId: $jobPostingId, candidateProfileId: $candidateProfileId) {
            displayName alreadyUnlocked freeLimit freeUsed freeRemaining
          }
        }
        """;

    private const string Unlock = """
        mutation UnlockJobApplicant($jobPostingId: UUID!, $candidateProfileId: UUID!) {
          unlockJobApplicant(jobPostingId: $jobPostingId, candidateProfileId: $candidateProfileId) {
            success accessSource freeLimit freeUsed freeRemaining paywallRequired errorCode
          }
        }
        """;

    [Fact]
    public async Task GrantsFiveDistinctUnlocksFromZeroThenRequiresPaymentAndReopensAcrossJobsForFree()
    {
        var organisation = Organisation.Create("Fixture applicant employer");
        var recruiter = UserAccount.Create("Fixture recruiter");
        var viewer = UserAccount.Create("Fixture viewer");
        var job = JobPosting.Create(organisation.Id, "Fixture job", "Fixture description", EngagementMode.FullTime);
        var repeatJob = JobPosting.Create(organisation.Id, "Fixture second job", "Fixture description", EngagementMode.FullTime);
        var candidates = new List<CandidateProfile>();

        await using (var seed = Context())
        {
            await seed.Database.MigrateAsync();
            seed.AddRange(organisation, recruiter, viewer, job, repeatJob,
                OrganisationMembership.Create(organisation.Id, recruiter.Id, OrganisationRole.Recruiter),
                OrganisationMembership.Create(organisation.Id, viewer.Id, OrganisationRole.Viewer));
            for (var index = 0; index < 7; index++)
            {
                var user = UserAccount.Create($"Fixture candidate user {index}");
                var candidate = CandidateProfile.Create(user.Id, $"Fixture applicant {index}");
                seed.AddRange(user, candidate, CandidateApplication.Create(candidate.Id, job.Id));
                candidates.Add(candidate);
                if (index == 6)
                    seed.Add(CandidateOrganisationBlock.Create(organisation.Id, candidate.Id, user.Id));
            }
            seed.Add(CandidateApplication.Create(candidates[0].Id, repeatJob.Id));
            await seed.SaveChangesAsync();
        }

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString }));
            builder.ConfigureServices(services => services.AddScoped(_ => Context()));
        });
        using var client = factory.CreateClient();

        Assert.Equal("UNAUTHENTICATED", Error(await QueryAsync(client, Read, job.Id, candidates[0].Id)));
        client.SignIn(factory, viewer.Id);
        Assert.Equal("FORBIDDEN", Error(await QueryAsync(client, Unlock, job.Id, candidates[0].Id)));
        client.SignIn(factory, Guid.NewGuid());
        Assert.Equal("FORBIDDEN", Error(await QueryAsync(client, Read, job.Id, candidates[0].Id)));
        client.SignIn(factory, recruiter.Id, "Candidate");
        Assert.Equal("FORBIDDEN", Error(await QueryAsync(client, Read, job.Id, candidates[0].Id)));
        client.SignIn(factory, recruiter.Id);
        Assert.Equal("APPLICANT_NOT_FOUND", Error(await QueryAsync(client, Unlock, repeatJob.Id, candidates[1].Id)));
        Assert.Equal("CANDIDATE_BLOCKED", Error(await QueryAsync(client, Unlock, job.Id, candidates[6].Id)));

        for (var index = 0; index < 5; index++)
        {
            var candidate = candidates[index];
            var masked = Result(await QueryAsync(client, Read, job.Id, candidate.Id), "jobApplicantAccess");
            Assert.False(masked.GetProperty("alreadyUnlocked").GetBoolean());
            Assert.StartsWith("Candidate ", masked.GetProperty("displayName").GetString());
            AssertUsage(masked, index);

            var decision = Result(await QueryAsync(client, Unlock, job.Id, candidate.Id), "unlockJobApplicant");
            Assert.True(decision.GetProperty("success").GetBoolean());
            Assert.False(decision.GetProperty("paywallRequired").GetBoolean());
            Assert.Equal(nameof(UnlockSource.FreeAllowance), decision.GetProperty("accessSource").GetString());
            AssertUsage(decision, index + 1);

            var profile = Result(await QueryAsync(client, Read, job.Id, candidate.Id), "jobApplicantAccess");
            Assert.True(profile.GetProperty("alreadyUnlocked").GetBoolean());
            Assert.Equal(candidate.DisplayName, profile.GetProperty("displayName").GetString());
            AssertUsage(profile, index + 1);
        }

        var sixth = Result(await QueryAsync(client, Unlock, job.Id, candidates[5].Id), "unlockJobApplicant");
        Assert.False(sixth.GetProperty("success").GetBoolean());
        Assert.True(sixth.GetProperty("paywallRequired").GetBoolean());
        AssertUsage(sixth, 5);
        var stillMasked = Result(await QueryAsync(client, Read, job.Id, candidates[5].Id), "jobApplicantAccess");
        Assert.False(stillMasked.GetProperty("alreadyUnlocked").GetBoolean());
        Assert.StartsWith("Candidate ", stillMasked.GetProperty("displayName").GetString());

        var reopen = Result(await QueryAsync(client, Read, repeatJob.Id, candidates[0].Id), "jobApplicantAccess");
        Assert.True(reopen.GetProperty("alreadyUnlocked").GetBoolean());
        Assert.Equal(candidates[0].DisplayName, reopen.GetProperty("displayName").GetString());
        AssertUsage(reopen, 5);
        var replay = Result(await QueryAsync(client, Unlock, repeatJob.Id, candidates[0].Id), "unlockJobApplicant");
        Assert.True(replay.GetProperty("success").GetBoolean());
        AssertUsage(replay, 5);

        await using var saved = Context();
        var access = await saved.OrganisationCommercialAccessStates.SingleAsync();
        Assert.Equal(5, access.FreeCandidateUnlockUsed);
        Assert.Equal(ResetCadence.None, access.ResetCadence);
        Assert.Equal(5, await saved.OrganisationCandidateUnlocks.CountAsync());
        Assert.Equal(candidates[5].Id, (await saved.CandidatePaywallEvents.SingleAsync()).CandidateProfileId);
        Assert.Empty(await saved.CandidateContactReveals.ToListAsync());

        var privateCandidate = await saved.CandidateProfiles.SingleAsync(profile => profile.Id == candidates[0].Id);
        privateCandidate.SetDiscoverability(CandidateDiscoverability.Private);
        await saved.SaveChangesAsync();
        Assert.Equal("CANDIDATE_NOT_DISCOVERABLE", Error(await QueryAsync(client, Read, repeatJob.Id, candidates[0].Id)));
    }

    private AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(database.ConnectionString).Options);

    private static async Task<JsonElement> QueryAsync(HttpClient client, string query, Guid jobPostingId, Guid candidateProfileId)
    {
        using var response = await client.PostAsJsonAsync("/graphql", new { query, variables = new { jobPostingId, candidateProfileId } });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static JsonElement Result(JsonElement response, string field)
    {
        if (response.TryGetProperty("errors", out var errors))
            Assert.Fail(errors.ToString());
        return response.GetProperty("data").GetProperty(field);
    }

    private static string? Error(JsonElement response) =>
        response.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString();

    private static void AssertUsage(JsonElement data, int used)
    {
        Assert.Equal(5, data.GetProperty("freeLimit").GetInt32());
        Assert.Equal(used, data.GetProperty("freeUsed").GetInt32());
        Assert.Equal(5 - used, data.GetProperty("freeRemaining").GetInt32());
    }
}
