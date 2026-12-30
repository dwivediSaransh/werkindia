using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.IntegrationTests.GraphQL.E04;

public sealed class ExposeBillingFlowTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task EmployerCanReadBillingAndStartCheckoutWithoutGrantingAPaidSubscription()
    {
        var organisation = Organisation.Create("Billing GraphQL fixture employer");
        var userId = Guid.NewGuid();
        var freePlan = SubscriptionPlan.Create("BILLING_FIXTURE_FREE", "Free billing fixture");
        var freeVersion = freePlan.AddVersion(BillingInterval.Monthly, "INR", 0m);
        var paidPlan = SubscriptionPlan.Create("BILLING_FIXTURE_PAID", "Paid billing fixture");
        var paidVersion = paidPlan.AddVersion(BillingInterval.Monthly, "INR", 99m);
        var now = DateTime.UtcNow;
        var subscription = OrganisationSubscription.Create(organisation.Id, freeVersion.Id, now, now.AddMonths(1));
        var usage = OrganisationCommercialAccessState.Create(organisation.Id, 5, ResetCadence.None);
        usage.IncrementUsed();

        await using (var seed = Context())
        {
            await seed.Database.MigrateAsync();
            seed.AddRange(organisation, freePlan, paidPlan, subscription, usage);
            await seed.SaveChangesAsync();
        }

        var memberships = new TestMemberships();
        memberships.Allow(organisation.Id, userId, OrganisationRole.BillingAdmin);
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString }));
            builder.ConfigureServices(services =>
            {
                services.AddScoped(_ => Context());
                services.AddSingleton<IndiaWorks.Application.Features.E02.Implement.IOrganisationMembershipRepository>(memberships);
                services.AddSingleton<ICheckoutPaymentProvider>(new CheckoutProvider());
            });
        });
        using var client = factory.CreateClient();
        client.SignIn(factory, userId);

        var billing = await QueryAsync(client, """
            query Billing($organisationId: UUID!) {
                getPlans { code monthlyAmount currency }
                subscription(organisationId: $organisationId) { planCode }
                usage(organisationId: $organisationId) { freeCandidateUnlockUsed freeCandidateUnlockRemaining }
            }
            """, new { organisationId = organisation.Id });
        var data = billing.GetProperty("data");
        var quotedPlan = Assert.Single(data.GetProperty("getPlans").EnumerateArray(), plan =>
            plan.GetProperty("code").GetString() == paidPlan.Code);
        Assert.Equal(99m, quotedPlan.GetProperty("monthlyAmount").GetDecimal());
        Assert.Equal("INR", quotedPlan.GetProperty("currency").GetString());
        Assert.Equal(freePlan.Code, data.GetProperty("subscription").GetProperty("planCode").GetString());
        Assert.Equal(1, data.GetProperty("usage").GetProperty("freeCandidateUnlockUsed").GetInt32());
        Assert.Equal(4, data.GetProperty("usage").GetProperty("freeCandidateUnlockRemaining").GetInt32());

        var directChange = await QueryAsync(client, """
            mutation Change($input: ChangePlanInputTypeInput!) { changePlan(input: $input) { id } }
            """, new { input = new { organisationId = organisation.Id, newPlanId = paidPlan.Id } });
        Assert.Equal("PAYMENT_REQUIRED",
            directChange.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());

        var checkout = await QueryAsync(client, """
            mutation Checkout($input: CreateCheckoutSessionInputTypeInput!) {
                createCheckoutSession(input: $input) { success sessionId }
            }
            """, new { input = new { organisationId = organisation.Id, planCode = paidPlan.Code } });
        var session = checkout.GetProperty("data").GetProperty("createCheckoutSession");
        Assert.True(session.GetProperty("success").GetBoolean());

        await using var saved = Context();
        var payment = await saved.PaymentCheckouts.SingleAsync();
        Assert.Equal(Guid.Parse(session.GetProperty("sessionId").GetString()!), payment.Id);
        Assert.Equal(paidVersion.Id, payment.PlanVersionId);
        Assert.Equal(99m, payment.Amount);
        Assert.Equal("Open", payment.Status);
        Assert.Equal(freeVersion.Id, (await saved.OrganisationSubscriptions.SingleAsync()).PlanId);
        Assert.False(await saved.PaymentTransactions.AnyAsync());
    }

    private AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(database.ConnectionString).Options);

    private static async Task<JsonElement> QueryAsync(HttpClient client, string query, object variables)
    {
        using var response = await client.PostAsJsonAsync("/graphql", new { query, variables });
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private sealed class CheckoutProvider : ICheckoutPaymentProvider
    {
        public Task<PaymentLinkCreation> CreateAsync(PaymentCheckout checkout, CancellationToken ct) =>
            Task.FromResult(new PaymentLinkCreation(true, "plink_billing_graphql_fixture", "https://rzp.io/rzp/billing-graphql-fixture"));

        public Task<CapturedCheckoutPayment> VerifyCapturedAsync(PaymentCheckout checkout, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<CheckoutCancellationState> CancelUnpaidAsync(PaymentCheckout checkout, CancellationToken ct) =>
            throw new NotSupportedException();

        public bool VerifyWebhook(string payload, string signature) => throw new NotSupportedException();
    }
}
