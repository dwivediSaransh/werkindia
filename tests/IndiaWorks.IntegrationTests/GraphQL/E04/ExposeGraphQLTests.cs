using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Domain.E04;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E04;

public sealed class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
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
                memberships.Allow(Guid.Parse("00000000-0000-0000-0000-000000000001"), Guid.Parse("00000000-0000-0000-0000-000000000002"), IndiaWorks.Domain.E02.OrganisationRole.Owner);
                services.AddSingleton<IndiaWorks.Application.Features.E02.Implement.IOrganisationMembershipRepository>(memberships);
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, Guid.Parse("00000000-0000-0000-0000-000000000002"));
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