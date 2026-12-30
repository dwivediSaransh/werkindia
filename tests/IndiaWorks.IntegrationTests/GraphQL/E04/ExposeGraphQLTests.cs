using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E04;

public sealed class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Guid OrganisationId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid OwnerId = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly Guid BillingAdminId = Guid.Parse("00000000-0000-0000-0000-000000000003");
    private static readonly Guid RecruiterId = Guid.Parse("00000000-0000-0000-0000-000000000004");

    private readonly CheckoutFixture _checkout = new(OrganisationId);
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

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
                services.AddScoped<ISubscriptionPlanRepository, FakeSubscriptionPlanRepository>();
                var memberships = new TestMemberships();
                memberships.Allow(OrganisationId, OwnerId, OrganisationRole.Owner);
                memberships.Allow(OrganisationId, BillingAdminId, OrganisationRole.BillingAdmin);
                memberships.Allow(OrganisationId, RecruiterId, OrganisationRole.Recruiter);
                services.AddSingleton<ISubscriptionCheckoutStore>(_checkout);
                services.AddSingleton<ICheckoutPaymentProvider>(_checkout);
                services.AddSingleton<IndiaWorks.Application.Features.E02.Implement.IOrganisationMembershipRepository>(memberships);
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, OwnerId);
    }

    [Fact]
    public async Task GetPlans_ReturnsListOfPlans()
    {
        // Arrange
        var query = new { query = "{ getPlans { id code name description isActive createdAt } }" };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", query);

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(content.TryGetProperty("errors", out _));
        var data = content.GetProperty("data");
        var plans = data.GetProperty("getPlans");
        Assert.True(plans.GetArrayLength() > 0);
        // Check the first plan has expected properties
        var firstPlan = plans[0];
        Assert.True(firstTryGetProperty(firstPlan, "id"));
        Assert.True(firstTryGetProperty(firstPlan, "code"));
        Assert.True(firstTryGetProperty(firstPlan, "name"));
        Assert.True(firstTryGetProperty(firstPlan, "description"));
        Assert.True(firstTryGetProperty(firstPlan, "isActive"));
        Assert.True(firstTryGetProperty(firstPlan, "createdAt"));
    }

    [Fact]
    public async Task CreateCheckoutSession_InvalidPlanCode_ReturnsValidationFailed()
    {
        // Arrange
        var query = new
        {
            query = @"mutation {
                createCheckoutSession(input: {
                    organisationId: ""00000000-0000-0000-0000-000000000001"",
                    planCode: ""INVALID_PLAN"",
                    successUrl: ""https://example.com/success"",
                    cancelUrl: ""https://example.com/cancel""
                }) {
                    sessionId
                    checkoutUrl
                }
            }"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", query);

        // Assert
        Assert.True(response.StatusCode == System.Net.HttpStatusCode.OK || response.StatusCode == System.Net.HttpStatusCode.BadRequest);
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(content.TryGetProperty("errors", out _));
        var errors = content.GetProperty("errors");
        Assert.True(errors.GetArrayLength() > 0);
        var firstError = errors[0];
        Assert.Equal("VALIDATION_FAILED", firstError.GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task BillingAdminCanCancelAnUnpaidCheckoutAndRetryWithoutCallingProviderAgain()
    {
        _client.SignIn(_factory, BillingAdminId);

        var cancelled = await CancelCheckoutAsync();
        var retry = await CancelCheckoutAsync();

        foreach (var result in new[] { cancelled, retry })
        {
            Assert.False(result.TryGetProperty("errors", out var errors), errors.ToString());
            var payload = result.GetProperty("data").GetProperty("cancelCheckout");
            Assert.True(payload.GetProperty("success").GetBoolean());
            Assert.Equal(_checkout.Session.Id, payload.GetProperty("checkoutId").GetGuid());
        }
        Assert.Equal("Cancelled", _checkout.Session.Status);
        Assert.Equal(1, _checkout.ProviderCalls);
    }

    [Theory]
    [InlineData("Employer", "FORBIDDEN")]
    [InlineData("Candidate", "FORBIDDEN")]
    [InlineData(null, "UNAUTHENTICATED")]
    public async Task CheckoutCancellationChecksRoleAndPersonaBeforeAccess(string? persona, string errorCode)
    {
        if (persona is null)
            _client.DefaultRequestHeaders.Authorization = null;
        else
            _client.SignIn(_factory, persona == "Candidate" ? OwnerId : RecruiterId, persona);

        var result = await CancelCheckoutAsync();

        Assert.Equal(errorCode, result.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());
        Assert.Equal(0, _checkout.StoreReads);
        Assert.Equal(0, _checkout.ProviderCalls);
        Assert.Equal("Open", _checkout.Session.Status);
    }

    private async Task<JsonElement> CancelCheckoutAsync()
    {
        var query = $$"""
            mutation {
                cancelCheckout(organisationId: "{{OrganisationId}}", checkoutId: "{{_checkout.Session.Id}}") {
                    success
                    checkoutId
                    errorCode
                }
            }
            """;
        using var response = await _client.PostAsJsonAsync("/graphql", new { query });
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private sealed class CheckoutFixture : ISubscriptionCheckoutStore, ICheckoutPaymentProvider
    {
        public CheckoutFixture(Guid organisationId)
        {
            Session = PaymentCheckout.Create(organisationId, Guid.NewGuid(), 99m, "INR", DateTime.UtcNow);
            Session.Open("plink_checkout_cancellation_fixture", "https://rzp.io/rzp/cancellation-fixture");
        }

        public PaymentCheckout Session { get; }
        public int StoreReads { get; private set; }
        public int ProviderCalls { get; private set; }

        public Task<PaymentCheckout?> GetAsync(Guid checkoutId, CancellationToken ct)
        {
            StoreReads++;
            return Task.FromResult(checkoutId == Session.Id ? Session : null);
        }

        public Task<bool> CloseUnpaidAsync(Guid checkoutId, CancellationToken ct, bool cancelled = false)
        {
            Assert.Equal(Session.Id, checkoutId);
            Session.CloseUnpaid(cancelled);
            return Task.FromResult(true);
        }

        public Task<CheckoutCancellationState> CancelUnpaidAsync(PaymentCheckout checkout, CancellationToken ct)
        {
            Assert.Same(Session, checkout);
            ProviderCalls++;
            return Task.FromResult(CheckoutCancellationState.Cancelled);
        }

        public Task<CheckoutClaim> ClaimAsync(Guid organisationId, SubscriptionPlanVersion version, CancellationToken ct)
            => throw new NotSupportedException();

        public Task SaveCreationAsync(Guid checkoutId, PaymentLinkCreation result, CancellationToken ct)
            => throw new NotSupportedException();

        public Task<bool> ActivateAsync(Guid checkoutId, string paymentId, DateTime paidAt, CancellationToken ct)
            => throw new NotSupportedException();

        public Task<PaymentLinkCreation> CreateAsync(PaymentCheckout checkout, CancellationToken ct)
            => throw new NotSupportedException();

        public Task<CapturedCheckoutPayment> VerifyCapturedAsync(PaymentCheckout checkout, CancellationToken ct)
            => throw new NotSupportedException();

        public bool VerifyWebhook(string payload, string signature) => throw new NotSupportedException();
    }

    private bool firstTryGetProperty(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out _);
    }

    private sealed class FakeSubscriptionPlanRepository : ISubscriptionPlanRepository
    {
        private readonly List<SubscriptionPlan> _plans = new();

        public FakeSubscriptionPlanRepository()
        {
            _plans.Add(SubscriptionPlan.Create("STARTER", "Starter Plan", "A starter plan for small teams"));
        }

        public Task<SubscriptionPlan?> GetByIdAsync(Guid planId, CancellationToken cancellationToken = default)
            => Task.FromResult(_plans.FirstOrDefault(p => p.Id == planId));

        public Task<IReadOnlyList<SubscriptionPlan>> GetActivePlansAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SubscriptionPlan>>(_plans);

        public Task<SubscriptionPlan?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
            => Task.FromResult(_plans.FirstOrDefault(p => p.Code == code));
    }
}