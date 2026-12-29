using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E09;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E09;

public sealed class CreateGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private static readonly FakeNotificationDeliveryRepository _deliveryRepo = new();
    private static readonly FakeOrganisationMembershipRepository _membershipRepo = new();

    private static readonly Guid CandidateProfileId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid OrgId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid CallerId = Guid.Parse("99999999-8888-7777-6666-555555555555");

    public CreateGraphQLTests(WebApplicationFactory<Program> factory)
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
                services.AddSingleton<INotificationDeliveryRepository>(_deliveryRepo);
                services.AddSingleton<IOrganisationMembershipRepository>(_membershipRepo);
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, CallerId, "Candidate");
    }

    [Fact]
    public async Task InAppNotifications_CandidateQuery_ReturnsSegregatedCandidateNotifications()
    {
        // Arrange
        _deliveryRepo.Clear();
        var pref = NotificationPreference.Create(CandidateProfileId, "JobMatch", "in-app", true);
        await _deliveryRepo.AddPreferenceAsync(pref);

        var delivery1 = NotificationDelivery.Create(pref.Id, "in-app", "SENT");
        var delivery2 = NotificationDelivery.Create(pref.Id, "in-app", "OPENED");
        delivery2.MarkOpened();

        await _deliveryRepo.AddDeliveryAsync(delivery1);
        await _deliveryRepo.AddDeliveryAsync(delivery2);

        var query = """
        query GetCandidateInAppNotifications($candidateProfileId: UUID!) {
            inAppNotifications(candidateProfileId: $candidateProfileId) {
                id
                title
                body
                purpose
                channel
                status
                isRead
            }
        }
        """;

        var request = new
        {
            query,
            variables = new { candidateProfileId = CandidateProfileId }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var items = body.GetProperty("data").GetProperty("inAppNotifications").EnumerateArray().ToList();

        Assert.Equal(2, items.Count);
        Assert.All(items, item =>
        {
            Assert.Equal("in-app", item.GetProperty("channel").GetString());
            Assert.Equal("JobMatch", item.GetProperty("purpose").GetString());
            Assert.NotNull(item.GetProperty("title").GetString());
            Assert.NotNull(item.GetProperty("body").GetString());
        });

        var unreadItem = items.First(x => x.GetProperty("id").GetString() == delivery1.Id.ToString());
        Assert.False(unreadItem.GetProperty("isRead").GetBoolean());

        var readItem = items.First(x => x.GetProperty("id").GetString() == delivery2.Id.ToString());
        Assert.True(readItem.GetProperty("isRead").GetBoolean());
    }

    [Fact]
    public async Task InAppNotifications_UnreadOnlyFilter_ReturnsOnlyUnread()
    {
        // Arrange
        _deliveryRepo.Clear();
        var pref = NotificationPreference.Create(CandidateProfileId, "ApplicationAlert", "in-app", true);
        await _deliveryRepo.AddPreferenceAsync(pref);

        var delivery1 = NotificationDelivery.Create(pref.Id, "in-app", "SENT");
        var delivery2 = NotificationDelivery.Create(pref.Id, "in-app", "OPENED");
        delivery2.MarkOpened();

        await _deliveryRepo.AddDeliveryAsync(delivery1);
        await _deliveryRepo.AddDeliveryAsync(delivery2);

        var query = """
        query GetUnreadNotifications($candidateProfileId: UUID!) {
            inAppNotifications(candidateProfileId: $candidateProfileId, unreadOnly: true) {
                id
                status
                isRead
            }
        }
        """;

        var request = new
        {
            query,
            variables = new { candidateProfileId = CandidateProfileId }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var items = body.GetProperty("data").GetProperty("inAppNotifications").EnumerateArray().ToList();

        Assert.Single(items);
        Assert.Equal(delivery1.Id.ToString(), items[0].GetProperty("id").GetString());
        Assert.False(items[0].GetProperty("isRead").GetBoolean());
    }

    [Fact]
    public async Task InAppNotifications_EmployerQuery_ReturnsEmployerNotifications()
    {
        await _membershipRepo.AddAsync(OrganisationMembership.Create(OrgId, CallerId, OrganisationRole.Recruiter));
        _client.SignIn(_factory, CallerId, "Employer");
        // Arrange
        _deliveryRepo.Clear();
        var employerPref = NotificationPreference.Create(OrgId, "ApplicantReceived", "in-app", true);
        await _deliveryRepo.AddPreferenceAsync(employerPref);

        var orgDelivery = NotificationDelivery.Create(employerPref.Id, "in-app", "SENT");
        await _deliveryRepo.AddDeliveryAsync(orgDelivery);

        var query = """
        query GetEmployerNotifications($orgId: UUID!) {
            inAppNotifications(organisationId: $orgId) {
                id
                purpose
                channel
                isRead
            }
        }
        """;

        var request = new
        {
            query,
            variables = new { orgId = OrgId }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var items = body.GetProperty("data").GetProperty("inAppNotifications").EnumerateArray().ToList();

        Assert.Single(items);
        Assert.Equal(orgDelivery.Id.ToString(), items[0].GetProperty("id").GetString());
        Assert.Equal("ApplicantReceived", items[0].GetProperty("purpose").GetString());
    }

    [Fact]
    public async Task MarkNotificationRead_ValidId_MarksAsReadSuccessfully()
    {
        // Arrange
        _deliveryRepo.Clear();
        var pref = NotificationPreference.Create(CandidateProfileId, "InterviewScheduled", "in-app", true);
        await _deliveryRepo.AddPreferenceAsync(pref);

        var delivery = NotificationDelivery.Create(pref.Id, "in-app", "SENT");
        await _deliveryRepo.AddDeliveryAsync(delivery);

        var mutation = """
        mutation MarkRead($input: MarkNotificationReadInput!) {
            markNotificationRead(input: $input) {
                success
                notificationId
                errorCode
                errorMessage
            }
        }
        """;

        var request = new
        {
            query = mutation,
            variables = new
            {
                input = new
                {
                    notificationId = delivery.Id,
                    candidateProfileId = CandidateProfileId
                }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var payload = body.GetProperty("data").GetProperty("markNotificationRead");

        Assert.True(payload.GetProperty("success").GetBoolean());
        Assert.Equal(delivery.Id.ToString(), payload.GetProperty("notificationId").GetString());

        // Verify status in repository
        var updated = await _deliveryRepo.GetDeliveryByIdAsync(delivery.Id);
        Assert.NotNull(updated);
        Assert.Equal("OPENED", updated!.Status);
        Assert.NotNull(updated.OpenedAt);
    }

    [Fact]
    public async Task MarkNotificationRead_NotFound_ReturnsFailurePayload()
    {
        // Arrange
        _deliveryRepo.Clear();
        var missingId = Guid.NewGuid();

        var mutation = """
        mutation MarkRead($input: MarkNotificationReadInput!) {
            markNotificationRead(input: $input) {
                success
                notificationId
                errorCode
                errorMessage
            }
        }
        """;

        var request = new
        {
            query = mutation,
            variables = new
            {
                input = new
                {
                    notificationId = missingId
                }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var payload = body.GetProperty("data").GetProperty("markNotificationRead");

        Assert.False(payload.GetProperty("success").GetBoolean());
        Assert.Equal("NOT_FOUND", payload.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task InAppNotifications_MissingBothIds_ThrowsValidationFailed()
    {
        // Arrange
        var query = """
        query GetNotifications {
            inAppNotifications {
                id
            }
        }
        """;

        var request = new { query };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.True(body.TryGetProperty("errors", out var errors));
        var error = errors.EnumerateArray().First();
        Assert.Equal("VALIDATION_FAILED", error.GetProperty("extensions").GetProperty("code").GetString());
    }

    private sealed class FakeNotificationDeliveryRepository : INotificationDeliveryRepository
    {
        private readonly List<NotificationPreference> _preferences = new();
        private readonly List<NotificationDelivery> _deliveries = new();

        public void Clear()
        {
            _preferences.Clear();
            _deliveries.Clear();
        }

        public Task<NotificationPreference?> GetPreferenceAsync(Guid candidateProfileId, string purpose, string channel, CancellationToken cancellationToken = default)
        {
            var p = _preferences.FirstOrDefault(x => x.CandidateProfileId == candidateProfileId &&
                string.Equals(x.Purpose, purpose, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.Channel, channel, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(p);
        }

        public Task AddPreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default)
        {
            _preferences.Add(preference);
            return Task.CompletedTask;
        }

        public Task UpdatePreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<NotificationDelivery?> GetDeliveryByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var d = _deliveries.FirstOrDefault(x => x.Id == id);
            return Task.FromResult(d);
        }

        public Task<NotificationDelivery?> GetDeliveryByProviderMessageIdAsync(string providerMessageId, CancellationToken cancellationToken = default)
        {
            var d = _deliveries.FirstOrDefault(x => x.ProviderMessageId == providerMessageId);
            return Task.FromResult(d);
        }

        public Task AddDeliveryAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default)
        {
            // Attach preference if available
            var pref = _preferences.FirstOrDefault(p => p.Id == delivery.NotificationPreferenceId);
            if (pref != null)
            {
                typeof(NotificationDelivery).GetProperty("NotificationPreference")?.SetValue(delivery, pref);
            }
            _deliveries.Add(delivery);
            return Task.CompletedTask;
        }

        public Task UpdateDeliveryAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByCandidateAsync(Guid candidateProfileId, bool unreadOnly = false, CancellationToken cancellationToken = default)
        {
            var matchingPrefIds = _preferences
                .Where(p => p.CandidateProfileId == candidateProfileId)
                .Select(p => p.Id)
                .ToHashSet();

            var list = _deliveries
                .Where(d => matchingPrefIds.Contains(d.NotificationPreferenceId) && d.Channel == "in-app")
                .AsEnumerable();

            if (unreadOnly)
            {
                list = list.Where(d => d.Status != "OPENED" && d.Status != "CLICKED" && d.OpenedAt == null);
            }

            return Task.FromResult<IReadOnlyList<NotificationDelivery>>(list.OrderByDescending(x => x.CreatedAt).ToList());
        }

        public Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByOrganisationAsync(Guid organisationId, bool unreadOnly = false, CancellationToken cancellationToken = default)
        {
            var matchingPrefIds = _preferences
                .Where(p => p.CandidateProfileId == organisationId)
                .Select(p => p.Id)
                .ToHashSet();

            var list = _deliveries
                .Where(d => matchingPrefIds.Contains(d.NotificationPreferenceId) && d.Channel == "in-app")
                .AsEnumerable();

            if (unreadOnly)
            {
                list = list.Where(d => d.Status != "OPENED" && d.Status != "CLICKED" && d.OpenedAt == null);
            }

            return Task.FromResult<IReadOnlyList<NotificationDelivery>>(list.OrderByDescending(x => x.CreatedAt).ToList());
        }

        public Task<bool> MarkDeliveryReadAsync(Guid deliveryId, DateTime? readAt = null, CancellationToken cancellationToken = default)
        {
            var delivery = _deliveries.FirstOrDefault(x => x.Id == deliveryId);
            if (delivery == null)
            {
                return Task.FromResult(false);
            }

            delivery.MarkOpened(readAt ?? DateTime.UtcNow);
            return Task.FromResult(true);
        }
    }

    private sealed class FakeOrganisationMembershipRepository : IOrganisationMembershipRepository
    {
        private readonly List<OrganisationMembership> _memberships = new();

        public void Clear() => _memberships.Clear();

        public void Add(OrganisationMembership membership) => _memberships.Add(membership);

        public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default)
        {
            _memberships.Add(membership);
            return Task.CompletedTask;
        }

        public Task<OrganisationMembership?> GetAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_memberships.FirstOrDefault(m => m.OrganisationId == organisationId && m.UserAccountId == userAccountId));
        }

        public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<OrganisationMembership>>(_memberships.Where(m => m.UserAccountId == userAccountId).ToList());
        }

        public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<OrganisationMembership>>(_memberships.Where(m => m.OrganisationId == organisationId).ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
