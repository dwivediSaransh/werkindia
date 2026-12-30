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
        await using var services = CreateServices();
        await using var setup = services.CreateAsyncScope();
        var db = setup.ServiceProvider.GetRequiredService<AppDbContext>();
        var (organisation, employer, candidates) = await SeedFreeAllowanceAsync(db, 4, ct);
        var first = new ProvisionCandidateUnlockRequest(organisation, employer, candidates[4]);
        var second = new ProvisionCandidateUnlockRequest(organisation, employer, candidates[5]);
        var results = await UnlockConcurrentlyAsync(services, first, second, ct);

        var winner = Assert.Single(results, result => result.Success);
        Assert.Equal(UnlockSource.FreeAllowance.ToString(), winner.AccessSource);
        Assert.Equal(5, winner.FreeUsed);
        Assert.Equal(0, winner.FreeRemaining);
        Assert.Single(results, result => !result.Success && result.PaywallRequired);
        var replay = await UnlockAsync(services, results[0].Success ? first : second, ct);
        Assert.True(replay.Success);
        Assert.Equal(5, replay.FreeUsed);
        Assert.Equal(0, replay.FreeRemaining);
        Assert.Equal(5, await db.OrganisationCandidateUnlocks.CountAsync(ct));
        Assert.Equal(5, await db.OrganisationCommercialAccessStates.Select(state => state.FreeCandidateUnlockUsed).SingleAsync(ct));
        Assert.Equal(1, await db.CandidatePaywallEvents.CountAsync(ct));
    }

    [Fact]
    public async Task Parallel_metered_requests_for_the_same_candidate_record_one_additional_usage_event()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        await using var services = CreateServices();
        await using var setup = services.CreateAsyncScope();
        var db = setup.ServiceProvider.GetRequiredService<AppDbContext>();
        var (organisation, employer, candidates) = await SeedFreeAllowanceAsync(db, 5, ct);
        var entitlement = EntitlementDefinition.Create("CANDIDATE_UNLOCK", "Candidate unlock", EntitlementUnit.Count, ResetCadence.BillingPeriod);
        var plan = SubscriptionPlan.Create("SYNTHETIC_METERED", "Synthetic metered plan");
        var version = plan.AddVersion(BillingInterval.Monthly, "INR", 99m);
        var now = DateTime.UtcNow;
        var subscription = OrganisationSubscription.Create(organisation, version.Id, now.AddDays(-1), now.AddDays(29));
        subscription.UpdateStatus(SubscriptionStatus.Active);
        var included = EntitlementUsageEvent.Create(organisation, entitlement.Code, version.Id, 1, "synthetic-included-use");
        db.AddRange(entitlement, plan, PlanEntitlement.Create(version, entitlement, limit: 1), subscription, included);
        await db.SaveChangesAsync(ct);

        var first = new ProvisionCandidateUnlockRequest(organisation, employer, candidates[5], "synthetic-meter-one");
        var second = first with { IdempotencyKey = "synthetic-meter-two" };
        var results = await UnlockConcurrentlyAsync(services, first, second, ct);

        Assert.All(results, result =>
        {
            Assert.True(result.Success);
            Assert.Equal(UnlockSource.PaidEntitlement.ToString(), result.AccessSource);
            Assert.Equal(5, result.FreeUsed);
        });
        var unlock = await db.OrganisationCandidateUnlocks.SingleAsync(entry => entry.CandidateProfileId == candidates[5], ct);
        Assert.Equal(UnlockSource.PaidEntitlement, unlock.Source);
        var usage = await db.EntitlementUsageEvents.SingleAsync(entry => entry.Id != included.Id, ct);
        Assert.Equal(organisation, usage.OrganisationId);
        Assert.Equal(entitlement.Code, usage.EntitlementDefinitionCode);
        Assert.Equal(version.Id, usage.PlanVersionId);
        Assert.Equal(1m, usage.Quantity);
        Assert.Contains(usage.IdempotencyKey, new[] { first.IdempotencyKey, second.IdempotencyKey });
        Assert.Empty(await db.CandidatePaywallEvents.ToListAsync(ct));
    }

    private ServiceProvider CreateServices()
    {
        fixture.ResetDatabase();
        var settings = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:IndiaWorksDb"] = fixture.ConnectionString })
            .Build();
        return new ServiceCollection().AddLogging().AddIndiaWorksApplication()
            .AddIndiaWorksInfrastructure(settings).BuildServiceProvider();
    }

    private static async Task<(Guid Organisation, Guid Employer, List<Guid> Candidates)> SeedFreeAllowanceAsync(
        AppDbContext db, int used, CancellationToken ct)
    {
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
            if (index < used)
            {
                db.Add(OrganisationCandidateUnlock.Create(organisation.Id, profile.Id, UnlockSource.FreeAllowance));
                access.IncrementUsed();
            }
        }
        await db.SaveChangesAsync(ct);
        return (organisation.Id, employer.Id, candidates);
    }

    private static async Task<ProvisionCandidateUnlockResult[]> UnlockConcurrentlyAsync(
        IServiceProvider services, ProvisionCandidateUnlockRequest first, ProvisionCandidateUnlockRequest second, CancellationToken ct)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<ProvisionCandidateUnlockResult> StartAsync(ProvisionCandidateUnlockRequest request)
        {
            await start.Task.WaitAsync(ct);
            return await UnlockAsync(services, request, ct);
        }
        var firstTask = StartAsync(first);
        var secondTask = StartAsync(second);
        start.SetResult();
        return await Task.WhenAll(firstTask, secondTask);
    }

    private static async Task<ProvisionCandidateUnlockResult> UnlockAsync(
        IServiceProvider services, ProvisionCandidateUnlockRequest request, CancellationToken ct)
    {
        await using var scope = services.CreateAsyncScope();
        var unlocks = scope.ServiceProvider.GetRequiredService<CandidateUnlockDecisionService>();
        return await unlocks.HandleAsync(request, ct);
    }
}
