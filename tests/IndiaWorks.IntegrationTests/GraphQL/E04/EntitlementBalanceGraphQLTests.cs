using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.IntegrationTests.GraphQL.E04;

public sealed class EntitlementBalanceGraphQLTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task BalancesUseEnabledPlanVersionAllowancesAndOnlyOrganisationUsageInTheMeterWindow()
    {
        var organisation = Organisation.Create("Entitlement balance fixture employer");
        var otherOrganisation = Organisation.Create("Unrelated employer fixture");
        var expiredOrganisation = Organisation.Create("Expired subscription fixture employer");
        var freeOrganisation = Organisation.Create("Free subscription fixture employer");
        var callerId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var plan = SubscriptionPlan.Create("BALANCE_FIXTURE", "Metered billing fixture");
        var version = plan.AddVersion(BillingInterval.Monthly, "INR", 99m);
        var otherVersion = plan.AddVersion(BillingInterval.Monthly, "INR", 89m);
        var freeVersion = plan.AddVersion(BillingInterval.Monthly, "INR", 0m);
        var subscription = OrganisationSubscription.Create(organisation.Id, version.Id, now.AddDays(-2), now.AddDays(28));
        subscription.UpdateStatus(SubscriptionStatus.Active);
        var expired = OrganisationSubscription.Create(expiredOrganisation.Id, version.Id, now.AddDays(-60), now.AddDays(-30));
        expired.UpdateStatus(SubscriptionStatus.Active);
        var free = OrganisationSubscription.Create(freeOrganisation.Id, freeVersion.Id, now.AddDays(-2), now.AddDays(28));

        var jobs = EntitlementDefinition.Create("FIXTURE_JOB_EXPORTS", "Job exports", EntitlementUnit.Count, ResetCadence.BillingPeriod);
        var slots = EntitlementDefinition.Create("JOB_SLOTS", "Job slots", EntitlementUnit.Count, ResetCadence.BillingPeriod);
        var credits = EntitlementDefinition.Create("FIXTURE_CREDITS", "Credits", EntitlementUnit.Credit, ResetCadence.None);
        var unset = EntitlementDefinition.Create("FIXTURE_UNSPECIFIED", "No configured limit", EntitlementUnit.Count, ResetCadence.BillingPeriod);
        var disabled = EntitlementDefinition.Create("FIXTURE_DISABLED", "Disabled entitlement", EntitlementUnit.Count, ResetCadence.BillingPeriod);
        var inactive = EntitlementDefinition.Create("FIXTURE_INACTIVE", "Inactive definition", EntitlementUnit.Count, ResetCadence.BillingPeriod);
        inactive.Deactivate();
        var published = PublishedJob(organisation.Id);
        var paused = PublishedJob(organisation.Id);
        paused.Pause();
        var otherPublished = PublishedJob(otherOrganisation.Id);

        await using (var seed = Context())
        {
            await seed.Database.MigrateAsync();
            var oldJobs = EntitlementUsageEvent.Create(organisation.Id, jobs.Code, version.Id, 3m, "jobs-outside-window");
            var oldCredits = EntitlementUsageEvent.Create(organisation.Id, credits.Code, version.Id, 1.25m, "credits-lifetime");
            seed.AddRange(organisation, otherOrganisation, expiredOrganisation, freeOrganisation, plan, subscription, expired, free,
                jobs, slots, credits, unset, disabled, inactive, published, paused, otherPublished,
                PlanEntitlement.Create(version, jobs, limit: 10m),
                PlanEntitlement.Create(version, slots, limit: 5m),
                PlanEntitlement.Create(otherVersion, jobs, limit: 55m),
                PlanEntitlement.Create(freeVersion, credits, limit: 9m),
                PlanEntitlement.Create(version, credits, limit: 4.5m),
                PlanEntitlement.Create(version, unset),
                PlanEntitlement.Create(version, disabled, enabled: false, limit: 4m),
                PlanEntitlement.Create(version, inactive, limit: 4m),
                EntitlementUsageEvent.Create(organisation.Id, jobs.Code, version.Id, 2m, "jobs-in-window"),
                EntitlementUsageEvent.Create(otherOrganisation.Id, jobs.Code, version.Id, 5m, "jobs-other-employer"),
                oldJobs, oldCredits);
            seed.Entry(oldJobs).Property(usage => usage.EventDate).CurrentValue = now.AddDays(-9);
            seed.Entry(oldCredits).Property(usage => usage.EventDate).CurrentValue = now.AddDays(-60);
            await seed.SaveChangesAsync();
        }

        var memberships = new TestMemberships();
        memberships.Allow(organisation.Id, callerId, OrganisationRole.BillingAdmin);
        memberships.Allow(expiredOrganisation.Id, callerId, OrganisationRole.BillingAdmin);
        memberships.Allow(freeOrganisation.Id, callerId, OrganisationRole.BillingAdmin);
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString }));
            builder.ConfigureServices(services =>
            {
                services.AddScoped(_ => Context());
                services.AddSingleton<IOrganisationMembershipRepository>(memberships);
            });
        });
        using var client = factory.CreateClient();
        client.SignIn(factory, callerId);

        var legacy = await QueryAsync(client, organisation.Id, "entitlementDefinitionCode limit used remaining");
        var rows = ReadBalances(legacy).EnumerateArray().ToArray();
        Assert.Equal(4, rows.Length);
        var jobExports = Assert.Single(rows, row => row.GetProperty("entitlementDefinitionCode").GetString() == jobs.Code);
        Assert.Equal(10, jobExports.GetProperty("limit").GetInt32());
        Assert.Equal(2, jobExports.GetProperty("used").GetInt32());
        Assert.Equal(8, jobExports.GetProperty("remaining").GetInt32());
        var jobSlots = Assert.Single(rows, row => row.GetProperty("entitlementDefinitionCode").GetString() == slots.Code);
        Assert.Equal(1, jobSlots.GetProperty("used").GetInt32());
        Assert.Equal(4, jobSlots.GetProperty("remaining").GetInt32());

        var exact = await QueryAsync(client, organisation.Id, "entitlementDefinitionCode unit cadence allowance consumption available");
        var balances = ReadBalances(exact).EnumerateArray().ToArray();
        var fractional = Assert.Single(balances, row => row.GetProperty("entitlementDefinitionCode").GetString() == credits.Code);
        Assert.Equal(4.5m, fractional.GetProperty("allowance").GetDecimal());
        Assert.Equal(1.25m, fractional.GetProperty("consumption").GetDecimal());
        Assert.Equal(3.25m, fractional.GetProperty("available").GetDecimal());
        var unspecified = Assert.Single(balances, row => row.GetProperty("entitlementDefinitionCode").GetString() == unset.Code);
        Assert.Equal(JsonValueKind.Null, unspecified.GetProperty("allowance").ValueKind);
        Assert.Equal(JsonValueKind.Null, unspecified.GetProperty("available").ValueKind);

        var empty = await QueryAsync(client, expiredOrganisation.Id, "entitlementDefinitionCode");
        Assert.Empty(ReadBalances(empty).EnumerateArray());
        var freeBalances = await QueryAsync(client, freeOrganisation.Id, "entitlementDefinitionCode");
        Assert.Empty(ReadBalances(freeBalances).EnumerateArray());
        var denied = await QueryAsync(client, otherOrganisation.Id, "entitlementDefinitionCode");
        Assert.Equal("FORBIDDEN", denied.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());
    }

    private AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(database.ConnectionString).Options);

    private static JsonElement ReadBalances(JsonElement result)
    {
        Assert.False(result.TryGetProperty("errors", out var errors), errors.ToString());
        return result.GetProperty("data").GetProperty("getEntitlementBalances");
    }

    private static JobPosting PublishedJob(Guid organisationId)
    {
        var job = JobPosting.Create(organisationId, "Fixture employer job", "Entitlement fixture", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        return job;
    }

    private static async Task<JsonElement> QueryAsync(HttpClient client, Guid organisationId, string fields)
    {
        var query = $$"""
            query Balances($organisationId: UUID!) {
              getEntitlementBalances(organisationId: $organisationId) { {{fields}} }
            }
            """;
        using var response = await client.PostAsJsonAsync("/graphql", new { query, variables = new { organisationId } });
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
