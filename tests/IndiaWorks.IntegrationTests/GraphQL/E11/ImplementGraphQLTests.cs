using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Api.GraphQL.E11.Types;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Application.Features.E11.Add;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using IndiaWorks.Domain.E11;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E11;

public sealed class ImplementGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    private static readonly Guid OrgId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid CallerUserId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid CandidateProfileId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid UserAccountId = Guid.Parse("77777777-7777-7777-7777-777777777777");

    private static readonly FakeOrganisationRepository _orgRepo = new();
    private static readonly FakeEntitlementEvaluatorRepository _entitlementRepo = new();
    private static readonly FakeCandidateUnlockRepository _unlockRepo = new();
    private static readonly FakeBlockedEmployerProvider _blockedProvider = new();
    private static readonly FakeJobApplicantsQueryRepository _applicantsRepo = new();
    private static readonly FakeCandidateApplicationRepository _applicationRepo = new();
    private static readonly FakeJobContactPolicyRepository _contactPolicyRepo = new();
    private static readonly FakeCandidatePrivacyRepository _privacyRepo = new();
    private static readonly InMemoryCandidateContactRevealRepository _revealRepo = new();

    public ImplementGraphQLTests(WebApplicationFactory<Program> factory)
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
                services.AddSingleton<IOrganisationRepository>(_orgRepo);
                services.AddScoped<IOrganisationMembershipRepository, OrganisationMembershipTestAdapter>();
                services.AddSingleton<IEntitlementEvaluatorRepository>(_entitlementRepo);
                services.AddSingleton<IOrganisationCandidateUnlockRepository>(_unlockRepo);
                services.AddSingleton<ICandidateBlockedEmployerProvider>(_blockedProvider);
                services.AddSingleton<IJobApplicantsQueryRepository>(_applicantsRepo);
                services.AddSingleton<ICandidateApplicationRepository>(_applicationRepo);
                services.AddSingleton<IJobContactPolicyRepository>(_contactPolicyRepo);
                services.AddSingleton<ICandidateCredentialAssetPrivacyWriteRepository>(_privacyRepo);
                services.AddSingleton<ICandidateContactRevealRepository>(_revealRepo);
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, CallerUserId, "Employer");
    }

    [Fact]
    public async Task RevealCandidateContact_HappyPath_ReturnsSuccess()
    {
        // Arrange
        var profile = CandidateProfile.Create(UserAccountId, "Rahul Sharma");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
        typeof(CandidateProfile).GetProperty("Id")?.SetValue(profile, CandidateProfileId);

        var consent = CandidateConsent.Create(CandidateProfileId, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(DateTime.UtcNow.AddDays(-1));

        _privacyRepo.Set(profile, new[] { consent });
        _orgRepo.SetIsMember(OrgId, CallerUserId, true);
        _unlockRepo.SetUnlock(OrgId, CandidateProfileId, UnlockSource.FreeAllowance);
        _applicantsRepo.SetContact(UserAccountId, "+919876543210", "rahul@example.com");

        var query = @"
            mutation RevealCandidateContact($input: RevealCandidateContactInput!) {
                revealCandidateContact(input: $input) {
                    success
                    reveal {
                        id
                        organisationId
                        employerUserAccountId
                        candidateProfileId
                        revealScope
                        reason
                        idempotencyKey
                        unlockSource
                    }
                    wasAlreadyRevealed
                    errorCode
                    errorMessage
                }
            }";

        var request = new
        {
            query,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = CandidateProfileId,
                    callerUserAccountId = CallerUserId,
                    idempotencyKey = "happy-path-reveal-1"
                }
            }
        };

        // Act
        var response = await _client.PostAsJsonAsync("/graphql", request);
        var responseContent = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Request failed with status {response.StatusCode}: {responseContent}");

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var data = body.GetProperty("data").GetProperty("revealCandidateContact");
        Assert.True(data.GetProperty("success").GetBoolean());
        var reveal = data.GetProperty("reveal");
        Assert.Equal(OrgId.ToString(), reveal.GetProperty("organisationId").GetString());
        Assert.Equal(CandidateProfileId.ToString(), reveal.GetProperty("candidateProfileId").GetString());
        Assert.Equal("happy-path-reveal-1", reveal.GetProperty("idempotencyKey").GetString());
    }

    [Fact]
    public async Task RevealCandidateContact_MissingIdempotencyKey_ReturnsValidationError()
    {
        _orgRepo.SetIsMember(OrgId, CallerUserId, true);
        var query = @"
            mutation RevealCandidateContact($input: RevealCandidateContactInput!) {
                revealCandidateContact(input: $input) {
                    success
                    errorCode
                    errorMessage
                }
            }";

        var request = new
        {
            query,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = CandidateProfileId,
                    callerUserAccountId = CallerUserId,
                    idempotencyKey = ""
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        var responseContent = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Request failed with status {response.StatusCode}: {responseContent}");

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("errors", out var errors), errors.ToString());
        var data = body.GetProperty("data").GetProperty("revealCandidateContact");
        Assert.False(data.GetProperty("success").GetBoolean());
        Assert.Equal("VALIDATION_FAILED", data.GetProperty("errorCode").GetString());
        Assert.Contains("IdempotencyKey is required", data.GetProperty("errorMessage").GetString());
    }

    [Fact]
    public async Task RevealCandidateContact_NotUnlocked_ReturnsContactRevealNotAllowed()
    {
        var candId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var profile = CandidateProfile.Create(userId, "Priya Singh");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
        typeof(CandidateProfile).GetProperty("Id")?.SetValue(profile, candId);

        var consent = CandidateConsent.Create(candId, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(DateTime.UtcNow.AddDays(-1));

        _privacyRepo.Set(profile, new[] { consent });
        _orgRepo.SetIsMember(OrgId, CallerUserId, true);
        // Do NOT set unlock for candId

        var query = @"
            mutation RevealCandidateContact($input: RevealCandidateContactInput!) {
                revealCandidateContact(input: $input) {
                    success
                    errorCode
                    errorMessage
                }
            }";

        var request = new
        {
            query,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = candId,
                    callerUserAccountId = CallerUserId,
                    idempotencyKey = "no-unlock-key"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = body.GetProperty("data").GetProperty("revealCandidateContact");
        Assert.False(data.GetProperty("success").GetBoolean());
        Assert.Equal(CandidateContactRevealErrorCodes.ContactRevealNotAllowed, data.GetProperty("errorCode").GetString());
        Assert.Contains("unlocked", data.GetProperty("errorMessage").GetString());
    }

    [Fact]
    public async Task RevealCandidateContact_BlockedEmployer_ReturnsContactRevealNotAllowed()
    {
        var candId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var profile = CandidateProfile.Create(userId, "Blocked Candidate");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
        typeof(CandidateProfile).GetProperty("Id")?.SetValue(profile, candId);

        var consent = CandidateConsent.Create(candId, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(DateTime.UtcNow.AddDays(-1));

        _privacyRepo.Set(profile, new[] { consent });
        _orgRepo.SetIsMember(OrgId, CallerUserId, true);
        _unlockRepo.SetUnlock(OrgId, candId, UnlockSource.FreeAllowance);
        _blockedProvider.SetBlocked(candId, OrgId, true);

        var query = @"
            mutation RevealCandidateContact($input: RevealCandidateContactInput!) {
                revealCandidateContact(input: $input) {
                    success
                    errorCode
                    errorMessage
                }
            }";

        var request = new
        {
            query,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = candId,
                    callerUserAccountId = CallerUserId,
                    idempotencyKey = "blocked-employer-key"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = body.GetProperty("data").GetProperty("revealCandidateContact");
        Assert.False(data.GetProperty("success").GetBoolean());
        Assert.Equal(CandidateContactRevealErrorCodes.ContactRevealNotAllowed, data.GetProperty("errorCode").GetString());
        Assert.Contains("blocked", data.GetProperty("errorMessage").GetString());
    }

    [Fact]
    public async Task RevealCandidateContact_UnauthorisedMember_ReturnsForbidden()
    {
        var nonMemberUserId = Guid.NewGuid();
        _client.SignIn(_factory, nonMemberUserId);

        var query = @"
            mutation RevealCandidateContact($input: RevealCandidateContactInput!) {
                revealCandidateContact(input: $input) {
                    success
                    errorCode
                    errorMessage
                }
            }";

        var request = new
        {
            query,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = CandidateProfileId,
                    callerUserAccountId = nonMemberUserId,
                    idempotencyKey = "unauth-key"
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        TestGraphQL.AssertError(body, "FORBIDDEN");
    }

    // ---------- Mocks & Fakes ----------

    private sealed class FakeCandidatePrivacyRepository : ICandidateCredentialAssetPrivacyWriteRepository
    {
        private readonly Dictionary<Guid, CandidateCredentialAssetPrivacyAggregate> _aggregates = new();

        public void Set(CandidateProfile profile, IEnumerable<CandidateConsent>? consents = null)
        {
            _aggregates[profile.Id] = new CandidateCredentialAssetPrivacyAggregate(
                profile,
                Array.Empty<CandidateCredential>(),
                Array.Empty<CandidateAsset>(),
                consents?.ToList() ?? new List<CandidateConsent>());
        }

        public void Clear() => _aggregates.Clear();

        public Task<CandidateCredentialAssetPrivacyAggregate?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
            => Task.FromResult(_aggregates.Values.FirstOrDefault(a => a.Profile.UserAccountId == userAccountId));

        public Task<CandidateCredentialAssetPrivacyAggregate?> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            _aggregates.TryGetValue(candidateProfileId, out var aggregate);
            return Task.FromResult(aggregate);
        }

        public Task<bool> CredentialTypeExistsAsync(long credentialTypeId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> AssetTypeExistsAsync(long assetTypeId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task AddCredentialAsync(CandidateCredential credential, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RemoveCredentialAsync(CandidateCredential credential, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RemoveAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddConsentAsync(CandidateConsent consent, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeOrganisationRepository : IOrganisationRepository
    {
        private readonly HashSet<(Guid OrgId, Guid UserId)> _members = new();

        public void SetIsMember(Guid orgId, Guid userId, bool isMember)
        {
            if (isMember) _members.Add((orgId, userId));
            else _members.Remove((orgId, userId));
        }

        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
            => Task.FromResult(_members.Contains((organisationId, userAccountId)));

        public Task AddAsync(Organisation organisation, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<Organisation?>(null);
        public Task<IReadOnlyList<Organisation>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());
        public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());
        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeCandidateUnlockRepository : IOrganisationCandidateUnlockRepository
    {
        private readonly Dictionary<(Guid OrgId, Guid CandId), OrganisationCandidateUnlock> _unlocks = new();

        public void SetUnlock(Guid orgId, Guid candId, UnlockSource source)
        {
            _unlocks[(orgId, candId)] = OrganisationCandidateUnlock.Create(orgId, candId, source);
        }

        public Task<OrganisationCandidateUnlock?> GetByOrganisationAndCandidateAsync(Guid organisationId, Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            _unlocks.TryGetValue((organisationId, candidateProfileId), out var unlock);
            return Task.FromResult(unlock);
        }

        public Task AddAsync(OrganisationCandidateUnlock unlock, CancellationToken cancellationToken = default)
        {
            _unlocks[(unlock.OrganisationId, unlock.CandidateProfileId)] = unlock;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<OrganisationCandidateUnlock>> GetByOrganisationIdAsync(Guid organisationId, int skip, int take, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<OrganisationCandidateUnlock>>(_unlocks.Values.Where(u => u.OrganisationId == organisationId).Skip(skip).Take(take).ToList());

        public Task<int> CountByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
            => Task.FromResult(_unlocks.Values.Count(u => u.OrganisationId == organisationId));

        public Task<int> CountByOrganisationAndSourceAsync(Guid organisationId, UnlockSource source, CancellationToken cancellationToken = default)
            => Task.FromResult(_unlocks.Values.Count(u => u.OrganisationId == organisationId && u.Source == source));

        public Task<bool> IsCandidateUnlockedAsync(Guid organisationId, Guid candidateProfileId, CancellationToken cancellationToken = default)
            => Task.FromResult(_unlocks.ContainsKey((organisationId, candidateProfileId)));

        public Task<IReadOnlySet<Guid>> GetUnlockedCandidateIdsAsync(Guid organisationId, IEnumerable<Guid> candidateProfileIds, CancellationToken cancellationToken = default)
        {
            var set = candidateProfileIds.Where(id => _unlocks.ContainsKey((organisationId, id))).ToHashSet();
            return Task.FromResult<IReadOnlySet<Guid>>(set);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeBlockedEmployerProvider : ICandidateBlockedEmployerProvider
    {
        private readonly HashSet<(Guid CandId, Guid OrgId)> _blocked = new();

        public void SetBlocked(Guid candId, Guid orgId, bool isBlocked)
        {
            if (isBlocked) _blocked.Add((candId, orgId));
            else _blocked.Remove((candId, orgId));
        }

        public Task<bool> IsEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken cancellationToken = default)
            => Task.FromResult(_blocked.Contains((candidateProfileId, organisationId)));
    }

    private sealed class FakeJobApplicantsQueryRepository : IJobApplicantsQueryRepository
    {
        private readonly Dictionary<Guid, (string? Phone, string? Email)> _contacts = new();

        public void SetContact(Guid userId, string? phone, string? email) => _contacts[userId] = (phone, email);

        public Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default) => Task.FromResult<JobPosting?>(null);
        public Task<int> CountApplicationsByJobAsync(Guid jobPostingId, string? status = null, string? stage = null, Guid? organisationId = null, CancellationToken ct = default) => Task.FromResult(0);
        public Task<IReadOnlyList<CandidateApplication>> GetApplicationsByJobAsync(Guid jobPostingId, int skip, int take, string? status = null, string? stage = null, Guid? organisationId = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CandidateApplication>>(Array.Empty<CandidateApplication>());
        public Task<IReadOnlySet<Guid>> GetUnlockedCandidateIdsAsync(Guid organisationId, IEnumerable<Guid> candidateProfileIds, CancellationToken ct = default) => Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>());
        public Task<IReadOnlyDictionary<Guid, EmployerCandidateRelationship>> GetRelationshipsAsync(Guid organisationId, IEnumerable<Guid> candidateProfileIds, CancellationToken ct = default) => Task.FromResult<IReadOnlyDictionary<Guid, EmployerCandidateRelationship>>(new Dictionary<Guid, EmployerCandidateRelationship>());
        public Task<IReadOnlyDictionary<Guid, (string? Phone, string? Email)>> GetUserContactDetailsAsync(IEnumerable<Guid> userAccountIds, CancellationToken ct = default)
        {
            var dict = userAccountIds.Where(id => _contacts.ContainsKey(id)).ToDictionary(id => id, id => _contacts[id]);
            return Task.FromResult<IReadOnlyDictionary<Guid, (string? Phone, string? Email)>>(dict);
        }
    }

    private sealed class FakeCandidateApplicationRepository : ICandidateApplicationRepository
    {
        public Task<CandidateApplication?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<CandidateApplication?>(null);
        public Task<CandidateApplication?> GetByCandidateAndJobAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default) => Task.FromResult<CandidateApplication?>(null);
        public Task<bool> HasAppliedAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default) => Task.FromResult(false);
        public Task<IReadOnlyList<CandidateApplication>> GetByCandidateProfileIdAsync(Guid candidateProfileId, int skip, int take, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CandidateApplication>>(Array.Empty<CandidateApplication>());
        public Task<int> CountByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default) => Task.FromResult(0);
        public Task AddAsync(CandidateApplication application, CancellationToken ct = default) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeJobContactPolicyRepository : IJobContactPolicyRepository
    {
        public Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default) => Task.FromResult<JobPosting?>(null);
        public Task<JobContactWindow?> GetContactWindowAsync(Guid jobPostingId, CancellationToken ct = default) => Task.FromResult<JobContactWindow?>(null);
        public Task<bool> HasActiveApplicationAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default) => Task.FromResult(false);
        public Task<bool> IsCandidateOrEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken ct = default) => Task.FromResult(false);
        public Task RecordContactEventAsync(CandidateContactEvent contactEvent, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeEntitlementEvaluatorRepository : IEntitlementEvaluatorRepository
    {
        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            var planId = Guid.NewGuid();
            var sub = OrganisationSubscription.Create(organisationId, planId, DateTime.UtcNow, DateTime.UtcNow.AddMonths(1));
            sub.UpdateStatus(SubscriptionStatus.Active);
            return Task.FromResult<OrganisationSubscription?>(sub);
        }

        public Task<PlanEntitlement?> GetPlanEntitlementAsync(Guid planId, string entitlementCode, CancellationToken cancellationToken = default)
        {
            var def = EntitlementDefinition.Create(entitlementCode, "Contact Reveal", EntitlementUnit.Count, ResetCadence.Monthly);
            var plan = SubscriptionPlan.Create("Starter", "starter-v1");
            var version = SubscriptionPlanVersion.Create(plan.Id, BillingInterval.Monthly, "INR", 1000m);
            var pe = PlanEntitlement.Create(version, def, true, 1000m);
            return Task.FromResult<PlanEntitlement?>(pe);
        }

        public Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(string entitlementCode, CancellationToken cancellationToken = default)
        {
            var def = EntitlementDefinition.Create(entitlementCode, "Contact Reveal", EntitlementUnit.Count, ResetCadence.Monthly);
            return Task.FromResult<EntitlementDefinition?>(def);
        }

        public Task<decimal> GetUsageAsync(Guid organisationId, string entitlementCode, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(0m);
        }
    }
}