using IndiaWorks.Application;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.IntegrationTests.Database.E04;

public sealed class CandidateFreeFiveConcurrencyTests(SqlServerContainerFixture fixture)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task Parallel_distinct_requests_share_only_the_last_free_slot()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var settings = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:IndiaWorksDb"] = fixture.ConnectionString })
            .Build();
        await using var services = new ServiceCollection().AddLogging().AddIndiaWorksApplication()
            .AddIndiaWorksInfrastructure(settings).BuildServiceProvider();
        await using var setup = services.CreateAsyncScope();
        var db = setup.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(ct);
        var organisation = Organisation.Create("Synthetic free-five employer");
        organisation.UpdateVerificationStatus(VerificationStatus.Verified);
        var employer = UserAccount.Create("Synthetic employer");
        db.Add(organisation);
        db.Add(employer);
        db.Add(OrganisationMembership.Create(organisation.Id, employer.Id, OrganisationRole.Owner));
        var access = OrganisationCommercialAccessState.Create(organisation.Id, 5, ResetCadence.None);
        access.SetProvisioned();
        db.Add(access);
        var candidates = new List<Guid>();
        for (var index = 0; index < 6; index++)
        {
            var candidate = UserAccount.Create($"Synthetic candidate {index}");
            var profile = CandidateProfile.Create(candidate.Id);
            profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
            db.Add(candidate);
            db.Add(profile);
            candidates.Add(profile.Id);
            if (index < 4)
            {
                db.Add(OrganisationCandidateUnlock.Create(organisation.Id, profile.Id, UnlockSource.FreeAllowance));
                access.IncrementUsed();
            }
        }
        await db.SaveChangesAsync(ct);

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<ProvisionCandidateUnlockResult> UnlockAsync(Guid candidateId)
        {
            await start.Task.WaitAsync(ct);
            await using var scope = services.CreateAsyncScope();
            var unlocks = scope.ServiceProvider.GetRequiredService<CandidateUnlockDecisionService>();
            return await unlocks.HandleAsync(new(organisation.Id, employer.Id, candidateId, null), ct);
        }
        var first = UnlockAsync(candidates[4]);
        var second = UnlockAsync(candidates[5]);
        start.SetResult();
        var results = await Task.WhenAll(first, second);

        var winner = Assert.Single(results, result => result.Success);
        Assert.Equal(UnlockSource.FreeAllowance.ToString(), winner.AccessSource);
        Assert.Equal(5, winner.FreeUsed);
        Assert.Equal(0, winner.FreeRemaining);
        Assert.Single(results, result => !result.Success && result.PaywallRequired);
        var replay = await UnlockAsync(results[0].Success ? candidates[4] : candidates[5]);
        Assert.True(replay.Success);
        Assert.Equal(5, replay.FreeUsed);
        Assert.Equal(0, replay.FreeRemaining);
        Assert.Equal(5, await db.OrganisationCandidateUnlocks.CountAsync(ct));
        Assert.Equal(5, await db.OrganisationCommercialAccessStates.Select(state => state.FreeCandidateUnlockUsed).SingleAsync(ct));
        Assert.Equal(1, await db.CandidatePaywallEvents.CountAsync(ct));
    }
}
