using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E12.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E12;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E12;

/// <summary>
/// GraphQL integration tests for promotion products query and promoteJob mutation (IW8-232 / PROMO-006).
/// Verifies credit cost, schedule, active promotion state, authorization, and validation error handling.
/// </summary>
public sealed class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private static readonly FakePromotionProductRepository _promotionProductRepo = new();
    private static readonly FakeJobPromotionRepository _jobPromotionRepo = new();
    private static readonly FakeOrganisationMembershipRepository _membershipRepo = new();
    private static readonly FakeJobPostingRepository _jobPostingRepo = new();
    private static readonly FakeEntitlementRepository _entitlementRepo = new();

    private static readonly Guid OrgId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid CallerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid JobPostingId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid PromotionProductId = Guid.Parse("44444444-4444-4444-4444-444444444444");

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
                services.AddSingleton<IPromotionProductRepository>(_promotionProductRepo);
                services.AddSingleton<IJobPromotionRepository>(_jobPromotionRepo);
                services.AddSingleton<IOrganisationMembershipRepository>(_membershipRepo);
                services.AddSingleton<IJobPostingRepository>(_jobPostingRepo);
                services.AddSingleton<IEntitlementEvaluatorRepository>(_entitlementRepo);
                services.AddSingleton<IEntitlementUsageEventRepository, FakeEntitlementUsageEventRepository>();
                services.AddSingleton<ILogger<PromotionPurchaseActivationService>>(NullLogger<PromotionPurchaseActivationService>.Instance);
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, CallerId, "Employer");
    }

    [Fact]
    public async Task GetPromotionProducts_HappyPath_ReturnsCreditCostScheduleAndBoost()
    {
        // Arrange
        var product1 = PromotionProduct.Create(
            PlacementType.Featured,
            30,
            100m,
            20,
            DateTime.UtcNow.AddDays(-10),
            DateTime.UtcNow.AddDays(20),
            PromotionStatus.Active);

        var product2 = PromotionProduct.Create(
            PlacementType.Standard,
            15,
            50m,
            10,
            DateTime.UtcNow.AddDays(-5),
            DateTime.UtcNow.AddDays(10),
            PromotionStatus.Active);

        var inactiveProduct = PromotionProduct.Create(
            PlacementType.Premium,
            7,
            150m,
            50,
            DateTime.UtcNow.AddDays(-10),
            DateTime.UtcNow.AddDays(2),
            PromotionStatus.Inactive);

        _promotionProductRepo.Clear();
        _promotionProductRepo.Add(product1);
        _promotionProductRepo.Add(product2);
        _promotionProductRepo.Add(inactiveProduct);

        var query = """
        query GetPromotionProducts {
            promotionProducts {
                id
                placementType
                duration
                creditCost
                boundedMaxBoost
                startDate
                endDate
                status
            }
        }
        """;

        var request = new { query };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var data = body.GetProperty("data").GetProperty("promotionProducts");
        var products = data.EnumerateArray().ToList();

        Assert.Equal(2, products.Count);

        var first = products[0];
        Assert.Equal(product1.Id.ToString(), first.GetProperty("id").GetString());
        Assert.Equal(product1.PlacementType.ToString().ToUpperInvariant(), first.GetProperty("placementType").GetString());
        Assert.Equal(product1.Duration, first.GetProperty("duration").GetInt32());
        Assert.Equal(product1.CreditCost, first.GetProperty("creditCost").GetDecimal());
        Assert.Equal(product1.BoundedMaxBoost, first.GetProperty("boundedMaxBoost").GetInt32());
        Assert.Equal(PromotionStatus.Active.ToString().ToUpperInvariant(), first.GetProperty("status").GetString());
    }

    [Fact]
    public async Task GetPromotionProducts_WithOrganisationId_ReturnsProductsSuccessfully()
    {
        // Arrange
        _promotionProductRepo.Clear();
        var product = PromotionProduct.Create(
            PlacementType.Standard,
            7,
            25m,
            15,
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(14),
            PromotionStatus.Active);
        _promotionProductRepo.Add(product);

        var query = """
        query GetPromotionProductsWithOrg($orgId: ID!) {
            promotionProducts(organisationId: $orgId) {
                id
                creditCost
                duration
                status
            }
        }
        """;

        var request = new
        {
            query,
            variables = new { orgId = OrgId.ToString() }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var data = body.GetProperty("data").GetProperty("promotionProducts");
        var products = data.EnumerateArray().ToList();
        Assert.Single(products);
        Assert.Equal(product.Id.ToString(), products[0].GetProperty("id").GetString());
        Assert.Equal(25m, products[0].GetProperty("creditCost").GetDecimal());
    }

    [Fact]
    public async Task PromoteJob_ValidRequest_ReturnsActiveJobPromotion()
    {
        // Arrange
        var product = PromotionProduct.Create(
            PlacementType.Featured,
            30,
            100m,
            20,
            DateTime.UtcNow.AddDays(-10),
            DateTime.UtcNow.AddDays(20),
            PromotionStatus.Active);

        _promotionProductRepo.Clear();
        _promotionProductRepo.Add(product);

        var job = JobPosting.Create(OrgId, "Staff Backend Engineer", "Build distributed systems", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        _jobPostingRepo.Clear();
        _jobPostingRepo.Set(job);

        _membershipRepo.Clear();
        _membershipRepo.SetMembership(OrganisationMembership.Create(OrgId, CallerId, OrganisationRole.Recruiter));

        _jobPromotionRepo.Clear();

        var query = """
        mutation PromoteJob($input: PromotionPurchaseActivationInput!) {
            promoteJob(input: $input) {
                id
                jobPostingId
                promotionProductId
                startDate
                endDate
                status
            }
        }
        """;

        var request = new
        {
            query,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    jobPostingId = job.Id,
                    promotionProductId = product.Id,
                    callerUserId = CallerId
                }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var data = body.GetProperty("data").GetProperty("promoteJob");
        Assert.Equal(job.Id.ToString(), data.GetProperty("jobPostingId").GetString());
        Assert.Equal(product.Id.ToString(), data.GetProperty("promotionProductId").GetString());
        Assert.Equal(PromotionStatus.Active.ToString().ToUpperInvariant(), data.GetProperty("status").GetString());

        var startDate = DateTime.Parse(data.GetProperty("startDate").GetString()!);
        var endDate = DateTime.Parse(data.GetProperty("endDate").GetString()!);
        Assert.True(endDate > startDate);
        Assert.InRange(endDate, startDate.AddDays(29), startDate.AddDays(31));
    }

    [Fact]
    public async Task PromoteJob_Unauthenticated_ReturnsUnauthenticated()
    {
        // Arrange: no callerUserId provided and no JWT claims
        var query = """
        mutation PromoteJob($input: PromotionPurchaseActivationInput!) {
            promoteJob(input: $input) {
                id
                status
            }
        }
        """;

        var request = new
        {
            query,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    jobPostingId = JobPostingId,
                    promotionProductId = PromotionProductId
                }
            }
        };

        // Act
        var response = await _factory.CreateClient().PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.True(body.TryGetProperty("errors", out var errors));
        var errorArray = errors.EnumerateArray().ToList();
        Assert.NotEmpty(errorArray);
        var code = errorArray[0].GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("UNAUTHENTICATED", code);
    }

    [Fact]
    public async Task PromoteJob_EmptyOrganisationId_ReturnsForbidden()
    {
        // Arrange: empty OrganisationId
        var query = """
        mutation PromoteJob($input: PromotionPurchaseActivationInput!) {
            promoteJob(input: $input) {
                id
                status
            }
        }
        """;

        var request = new
        {
            query,
            variables = new
            {
                input = new
                {
                    organisationId = Guid.Empty,
                    jobPostingId = JobPostingId,
                    promotionProductId = PromotionProductId,
                    callerUserId = CallerId
                }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.True(body.TryGetProperty("errors", out var errors));
        var errorArray = errors.EnumerateArray().ToList();
        Assert.NotEmpty(errorArray);
        var code = errorArray[0].GetProperty("extensions").GetProperty("code").GetString();
        Assert.Equal("FORBIDDEN", code);
    }

    // ---------- Test Doubles ----------

    private sealed class FakePromotionProductRepository : IPromotionProductRepository
    {
        private readonly List<PromotionProduct> _items = new();

        public void Add(PromotionProduct item) => _items.Add(item);
        public void Clear() => _items.Clear();

        public Task<PromotionProduct?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(p => p.Id == id));

        public Task<IReadOnlyList<PromotionProduct>> GetActiveProductsAsync(CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var active = _items.Where(p =>
                p.Status == PromotionStatus.Active &&
                (!p.StartDate.HasValue || p.StartDate.Value <= now) &&
                (!p.EndDate.HasValue || p.EndDate.Value >= now))
                .ToList();
            return Task.FromResult<IReadOnlyList<PromotionProduct>>(active);
        }

        public Task AddAsync(PromotionProduct product, CancellationToken cancellationToken = default)
        {
            _items.Add(product);
            return Task.CompletedTask;
        }


        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobPromotionRepository : IJobPromotionRepository
    {
        private readonly List<JobPromotion> _items = new();

        public void Add(JobPromotion item) => _items.Add(item);
        public void Clear() => _items.Clear();

        public Task<JobPromotion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_items.FirstOrDefault(j => j.Id == id));

        public Task<JobPromotion?> GetActivePromotionByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            return Task.FromResult(_items.FirstOrDefault(j =>
                j.JobPostingId == jobPostingId &&
                j.Status == PromotionStatus.Active &&
                j.EndDate >= now));
        }

        public Task<IReadOnlyList<JobPromotion>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<JobPromotion>>(_items.Where(j => j.JobPostingId == jobPostingId).ToList());

        public Task AddAsync(JobPromotion promotion, CancellationToken cancellationToken = default)
        {
            _items.Add(promotion);
            return Task.CompletedTask;
        }


        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeOrganisationMembershipRepository : IOrganisationMembershipRepository
    {
        private readonly Dictionary<(Guid OrganisationId, Guid UserAccountId), OrganisationMembership> _members = new();

        public void SetMembership(OrganisationMembership membership)
        {
            _members[(membership.OrganisationId, membership.UserAccountId)] = membership;
        }

        public void Clear() => _members.Clear();

        public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default)
        {
            _members[(membership.OrganisationId, membership.UserAccountId)] = membership;
            return Task.CompletedTask;
        }

        public Task<OrganisationMembership?> GetAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
        {
            if (_members.TryGetValue((organisationId, userAccountId), out var membership))
            {
                return Task.FromResult<OrganisationMembership?>(membership);
            }
            return Task.FromResult<OrganisationMembership?>(null);
        }

        public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
        {
            var result = _members.Values
                .Where(m => m.UserAccountId == userAccountId)
                .ToList();
            return Task.FromResult<IReadOnlyList<OrganisationMembership>>(result);
        }

        public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            var result = _members.Values
                .Where(m => m.OrganisationId == organisationId)
                .ToList();
            return Task.FromResult<IReadOnlyList<OrganisationMembership>>(result);
        }


        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobPostingRepository : IJobPostingRepository
    {
        private JobPosting? _jobPosting;

        public void Set(JobPosting jobPosting) => _jobPosting = jobPosting;
        public void Clear() => _jobPosting = null;

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _jobPosting = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_jobPosting?.Id == id ? _jobPosting : null);


        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeEntitlementRepository : IEntitlementEvaluatorRepository
    {
        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            var plan = SubscriptionPlan.Create("GROWTH", "Growth Plan");
            var version = plan.AddVersion(BillingInterval.Monthly, "INR");
            var sub = OrganisationSubscription.Create(organisationId, version.Id, DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(25));
            sub.UpdateStatus(SubscriptionStatus.Active);
            return Task.FromResult<OrganisationSubscription?>(sub);
        }

        public Task<PlanEntitlement?> GetPlanEntitlementAsync(Guid planId, string entitlementCode, CancellationToken cancellationToken = default)
        {
            var plan = SubscriptionPlan.Create("GROWTH", "Growth Plan");
            var version = plan.AddVersion(BillingInterval.Monthly, "INR");
            var def = EntitlementDefinition.Create(entitlementCode, "Job Promotions", EntitlementUnit.Count, ResetCadence.Monthly);
            var pe = PlanEntitlement.Create(version, def, true, 1000m);
            return Task.FromResult<PlanEntitlement?>(pe);
        }

        public Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(string entitlementCode, CancellationToken cancellationToken = default)
        {
            var def = EntitlementDefinition.Create(entitlementCode, "Job Promotions", EntitlementUnit.Count, ResetCadence.Monthly);
            return Task.FromResult<EntitlementDefinition?>(def);
        }

        public Task<decimal> GetUsageAsync(Guid organisationId, string entitlementCode, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(0m);
        }
    }

    private sealed class FakeEntitlementUsageEventRepository : IEntitlementUsageEventRepository
    {
        private readonly List<EntitlementUsageEvent> _events = new();

        public Task AddAsync(EntitlementUsageEvent usageEvent, CancellationToken cancellationToken = default)
        {
            _events.Add(usageEvent);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<EntitlementUsageEvent>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<EntitlementUsageEvent>>(_events.ToList());

        public Task<bool> ExistsByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_events.Any(e => e.IdempotencyKey == idempotencyKey));
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
