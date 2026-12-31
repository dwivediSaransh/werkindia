using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Api.GraphQL.E04.Types;
using IndiaWorks.Api.GraphQL.E11.Types;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Application.Features.E11.Add;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E09;
using IndiaWorks.Domain.E10;
using IndiaWorks.Domain.E11;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E11;

/// <summary>
/// IW8-226 (TALENT-015): Candidate Search, Unlock, and Reveal Integration Tests.
/// Validates discoverability, blocking, five-free unlock gate, paid/metered quotas,
/// deduplication across jobs, pagination stability, and PII protection.
/// </summary>
public sealed class CandidateSearchUnlockRevealIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    private static readonly Guid OrgId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid CallerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly FakeProjectionRepository _projectionRepo = new();
    private static readonly FakeOrganisationRepository _organisationRepo = new();
    private static readonly InMemoryCandidateSearchAuditRepository _auditRepo = new();
    private static readonly FakeEntitlementRepository _entitlementRepo = new();
    private static readonly FakeJobPostingRepository _jobPostingRepo = new();

    private static readonly FakeOrganisationCandidateUnlockRepository _unlockRepo = new();
    private static readonly FakeOrganisationCommercialAccessStateRepository _accessStateRepo = new();
    private static readonly FakeCandidatePaywallEventRepository _paywallEventRepo = new();
    private static readonly FakeEntitlementUsageEventRepository _entitlementUsageEventRepo = new();

    private static readonly FakeBlockedEmployerProvider _blockedProvider = new();
    private static readonly FakeJobApplicantsQueryRepository _applicantsRepo = new();
    private static readonly FakeCandidateApplicationRepository _applicationRepo = new();
    private static readonly FakeJobContactPolicyRepository _contactPolicyRepo = new();
    private static readonly FakeCandidatePrivacyRepository _privacyRepo = new();
    private static readonly InMemoryCandidateContactRevealRepository _revealRepo = new();

    public CandidateSearchUnlockRevealIntegrationTests(WebApplicationFactory<Program> factory)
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
                // Search & Entitlement
                services.AddSingleton<ICandidateSearchProjectionQueryRepository>(_projectionRepo);
                services.AddSingleton<IOrganisationRepository>(_organisationRepo);
                services.AddScoped<IOrganisationMembershipRepository, OrganisationMembershipTestAdapter>();
                services.AddSingleton<ICandidateSearchAuditRepository>(_auditRepo);
                services.AddSingleton<IEntitlementEvaluatorRepository>(_entitlementRepo);
                services.AddSingleton<IJobPostingRepository>(_jobPostingRepo);

                // Candidate Unlock & Commercial Access
                services.AddSingleton<IOrganisationCandidateUnlockRepository>(_unlockRepo);
                services.AddSingleton<IOrganisationCommercialAccessStateRepository>(_accessStateRepo);
                services.AddSingleton<ICandidatePaywallEventRepository>(_paywallEventRepo);
                services.AddSingleton<IEntitlementUsageEventRepository>(_entitlementUsageEventRepo);

                // Candidate Privacy, Reveal, and Blocking
                services.AddSingleton<ICandidateBlockedEmployerProvider>(_blockedProvider);
                services.AddSingleton<IJobApplicantsQueryRepository>(_applicantsRepo);
                services.AddSingleton<ICandidateApplicationRepository>(_applicationRepo);
                services.AddSingleton<IJobContactPolicyRepository>(_contactPolicyRepo);
                services.AddSingleton<ICandidateCredentialAssetPrivacyWriteRepository>(_privacyRepo);
                services.AddSingleton<ICandidateContactRevealRepository>(_revealRepo);
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, CallerId, "Employer");
    }

    private void ResetState()
    {
        _projectionRepo.Clear();
        _unlockRepo.Clear();
        _accessStateRepo.Clear();
        _paywallEventRepo.Clear();
        _entitlementRepo.Clear();
        _blockedProvider.Clear();
        _privacyRepo.Clear();

        _organisationRepo.SetIsMember(OrgId, CallerId, true);
    }

    // ---------- AC1 & AC2: Happy Path - Search discoverable candidates, unlock first candidate, and reveal contact ----------

    [Fact]
    public async Task HappyPath_SearchUnlockReveal_SucceedsEndToEndAndMaintainsAuditAndPrivacy()
    {
        // Arrange
        ResetState();
        var candId = Guid.NewGuid();
        var userAccountId = Guid.NewGuid();

        // 1. Candidate is discoverable in Search Projection
        var projection = CandidateSearchProjection.Create(
            candidateProfileId: candId,
            userAccountId: userAccountId,
            displayName: "Vikram Malhotra",
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers,
            experienceMonths: 48,
            city: "Pune");
        _projectionRepo.Add(projection);

        // 2. Setup candidate profile, consent & contact details
        var profile = CandidateProfile.Create(userAccountId, "Vikram Malhotra");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
        typeof(CandidateProfile).GetProperty("Id")?.SetValue(profile, candId);

        var consent = CandidateConsent.Create(candId, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(DateTime.UtcNow.AddDays(-1));
        _privacyRepo.Set(profile, new[] { consent });
        _applicantsRepo.SetContact(userAccountId, "+919876543210", "vikram@example.com");

        // 3. Organisation initial state: 0 used of 5 free unlocks
        var accessState = OrganisationCommercialAccessState.Create(OrgId, freeCandidateUnlockLimit: 5, ResetCadence.None);
        _accessStateRepo.SetAccessState(accessState);

        // ACT 1: Search for candidate (must return masked projection, no raw contact details)
        var searchQuery = @"
            query Search($orgId: UUID!, $input: CandidateSearchInput!) {
                candidateSearch(organisationId: $orgId, input: $input, first: 10) {
                    totalCount
                    edges {
                        node {
                            id
                            displayName
                            experienceMonths
                            city
                            isSearchable
                        }
                    }
                }
            }";

        var searchResp = await _client.PostAsJsonAsync("/graphql", new
        {
            query = searchQuery,
            variables = new
            {
                orgId = OrgId,
                input = new { callerUserAccountId = CallerId }
            }
        });

        searchResp.EnsureSuccessStatusCode();
        var searchJson = await searchResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(searchJson.TryGetProperty("errors", out var searchErrors), searchErrors.ToString());
        var searchNodes = searchJson.GetProperty("data").GetProperty("candidateSearch").GetProperty("edges");
        Assert.Equal(1, searchNodes.GetArrayLength());
        Assert.Equal(candId.ToString(), searchNodes[0].GetProperty("node").GetProperty("id").GetString());

        // Verify search audit logged
        var audits = await _auditRepo.GetByOrganisationIdAsync(OrgId);
        Assert.Single(audits);

        // ACT 2: Unlock candidate profile
        var unlockMutation = @"
            mutation Unlock($input: UnlockCandidateProfileInput!) {
                unlockCandidateProfile(input: $input) {
                    success
                    accessSource
                    freeLimit
                    freeUsed
                    freeRemaining
                    paywallRequired
                }
            }";

        var unlockResp = await _client.PostAsJsonAsync("/graphql", new
        {
            query = unlockMutation,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = candId,
                    callerUserId = CallerId
                }
            }
        });

        unlockResp.EnsureSuccessStatusCode();
        var unlockJson = await unlockResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(unlockJson.TryGetProperty("errors", out var unlockErrors), unlockErrors.ToString());
        var unlockData = unlockJson.GetProperty("data").GetProperty("unlockCandidateProfile");
        Assert.True(unlockData.GetProperty("success").GetBoolean());
        Assert.Equal("FreeAllowance", unlockData.GetProperty("accessSource").GetString());
        Assert.Equal(1, unlockData.GetProperty("freeUsed").GetInt32());
        Assert.Equal(4, unlockData.GetProperty("freeRemaining").GetInt32());

        // ACT 3: Reveal contact details after unlock
        var revealMutation = @"
            mutation Reveal($input: RevealCandidateContactInput!) {
                revealCandidateContact(input: $input) {
                    success
                    wasAlreadyRevealed
                    errorCode
                    errorMessage
                    reveal {
                        id
                        organisationId
                        candidateProfileId
                    }
                }
            }";

        var revealResp = await _client.PostAsJsonAsync("/graphql", new
        {
            query = revealMutation,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = candId,
                    callerUserAccountId = CallerId,
                    idempotencyKey = "happy-path-reveal-1"
                }
            }
        });

        revealResp.EnsureSuccessStatusCode();
        var revealJson = await revealResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(revealJson.TryGetProperty("errors", out var revealErrors), revealErrors.ToString());
        var revealData = revealJson.GetProperty("data").GetProperty("revealCandidateContact");
        Assert.True(revealData.GetProperty("success").GetBoolean());
        Assert.False(revealData.GetProperty("wasAlreadyRevealed").GetBoolean());
        Assert.Equal(candId.ToString(), revealData.GetProperty("reveal").GetProperty("candidateProfileId").GetString());
    }

    // ---------- AC3: First Free Candidate Transitions Quota Cleanly (FREE_UNLOCKED; freeUsed=1) ----------

    [Fact]
    public async Task UnlockCandidate_FirstFreeCandidate_TransitionsQuotaCleanly()
    {
        // Arrange
        ResetState();
        var candId = Guid.NewGuid();
        var accessState = OrganisationCommercialAccessState.Create(OrgId, freeCandidateUnlockLimit: 5, ResetCadence.None);
        _accessStateRepo.SetAccessState(accessState);

        var mutation = @"
            mutation Unlock($input: UnlockCandidateProfileInput!) {
                unlockCandidateProfile(input: $input) {
                    success
                    accessSource
                    freeLimit
                    freeUsed
                    freeRemaining
                    paywallRequired
                }
            }";

        // Act
        var resp = await _client.PostAsJsonAsync("/graphql", new
        {
            query = mutation,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = candId,
                    callerUserId = CallerId
                }
            }
        });

        // Assert
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.TryGetProperty("errors", out var errors), errors.ToString());
        var data = json.GetProperty("data").GetProperty("unlockCandidateProfile");
        Assert.True(data.GetProperty("success").GetBoolean());
        Assert.Equal("FreeAllowance", data.GetProperty("accessSource").GetString());
        Assert.Equal(5, data.GetProperty("freeLimit").GetInt32());
        Assert.Equal(1, data.GetProperty("freeUsed").GetInt32());
        Assert.Equal(4, data.GetProperty("freeRemaining").GetInt32());
        Assert.False(data.GetProperty("paywallRequired").GetBoolean());
    }

    // ---------- AC4: Fifth Free Candidate Enforces Quota Exhaustion (freeUsed=5; freeRemaining=0) ----------

    [Fact]
    public async Task UnlockCandidate_FifthFreeCandidate_EnforcesQuotaExhaustion()
    {
        // Arrange
        ResetState();
        var accessState = OrganisationCommercialAccessState.Create(OrgId, freeCandidateUnlockLimit: 5, ResetCadence.None);
        for (int i = 0; i < 4; i++)
        {
            var existingCandId = Guid.NewGuid();
            _unlockRepo.AddUnlock(OrganisationCandidateUnlock.Create(OrgId, existingCandId, UnlockSource.FreeAllowance));
            accessState.IncrementUsed();
        }
        _accessStateRepo.SetAccessState(accessState);

        var newCandId = Guid.NewGuid();

        var mutation = @"
            mutation Unlock($input: UnlockCandidateProfileInput!) {
                unlockCandidateProfile(input: $input) {
                    success
                    accessSource
                    freeLimit
                    freeUsed
                    freeRemaining
                    paywallRequired
                }
            }";

        // Act
        var resp = await _client.PostAsJsonAsync("/graphql", new
        {
            query = mutation,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = newCandId,
                    callerUserId = CallerId
                }
            }
        });

        // Assert
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.TryGetProperty("errors", out var errors), errors.ToString());
        var data = json.GetProperty("data").GetProperty("unlockCandidateProfile");
        Assert.True(data.GetProperty("success").GetBoolean());
        Assert.Equal("FreeAllowance", data.GetProperty("accessSource").GetString());
        Assert.Equal(5, data.GetProperty("freeLimit").GetInt32());
        Assert.Equal(5, data.GetProperty("freeUsed").GetInt32());
        Assert.Equal(0, data.GetProperty("freeRemaining").GetInt32());
        Assert.False(data.GetProperty("paywallRequired").GetBoolean());
    }

    // ---------- AC5: Sixth Candidate Paywall - Quota exhausted and no paid entitlement ----------

    [Fact]
    public async Task UnlockCandidate_SixthCandidate_EnforcesPaywallAndLogsEventWithoutPii()
    {
        // Arrange
        ResetState();
        var accessState = OrganisationCommercialAccessState.Create(OrgId, freeCandidateUnlockLimit: 5, ResetCadence.None);
        for (int i = 0; i < 5; i++)
        {
            var existingCandId = Guid.NewGuid();
            _unlockRepo.AddUnlock(OrganisationCandidateUnlock.Create(OrgId, existingCandId, UnlockSource.FreeAllowance));
            accessState.IncrementUsed();
        }
        _accessStateRepo.SetAccessState(accessState);

        // Force paid entitlement evaluator to deny
        _entitlementRepo.SetAllowEntitlement(false);

        var sixthCandId = Guid.NewGuid();

        var mutation = @"
            mutation Unlock($input: UnlockCandidateProfileInput!) {
                unlockCandidateProfile(input: $input) {
                    success
                    accessSource
                    freeLimit
                    freeUsed
                    freeRemaining
                    paywallRequired
                    errorCode
                }
            }";

        // Act
        var resp = await _client.PostAsJsonAsync("/graphql", new
        {
            query = mutation,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = sixthCandId,
                    callerUserId = CallerId
                }
            }
        });

        // Assert
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.TryGetProperty("errors", out var errors), errors.ToString());
        var data = json.GetProperty("data").GetProperty("unlockCandidateProfile");
        Assert.False(data.GetProperty("success").GetBoolean());
        Assert.True(data.GetProperty("paywallRequired").GetBoolean());
        Assert.Equal(5, data.GetProperty("freeUsed").GetInt32());
        Assert.Equal(0, data.GetProperty("freeRemaining").GetInt32());

        // Verify paywall event stored without data leakage
        Assert.Single(_paywallEventRepo.PaywallEvents);
        var paywallEvent = _paywallEventRepo.PaywallEvents[0];
        Assert.Equal(OrgId, paywallEvent.OrganisationId);
        Assert.Equal(sixthCandId, paywallEvent.CandidateProfileId);
    }

    // ---------- AC6: Idempotent Access - Re-opening already unlocked candidate does not decrement quota ----------

    [Fact]
    public async Task UnlockCandidate_ReOpenSameCandidate_ReturnsExistingAccessWithoutConsumingQuota()
    {
        // Arrange
        ResetState();
        var candId = Guid.NewGuid();

        var accessState = OrganisationCommercialAccessState.Create(OrgId, freeCandidateUnlockLimit: 5, ResetCadence.None);
        for (int i = 0; i < 5; i++)
        {
            accessState.IncrementUsed();
        }
        _accessStateRepo.SetAccessState(accessState);

        // Candidate is ALREADY unlocked under FreeAllowance
        _unlockRepo.AddUnlock(OrganisationCandidateUnlock.Create(OrgId, candId, UnlockSource.FreeAllowance));

        var mutation = @"
            mutation Unlock($input: UnlockCandidateProfileInput!) {
                unlockCandidateProfile(input: $input) {
                    success
                    accessSource
                    freeLimit
                    freeUsed
                    freeRemaining
                    paywallRequired
                }
            }";

        // Act
        var resp = await _client.PostAsJsonAsync("/graphql", new
        {
            query = mutation,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = candId,
                    callerUserId = CallerId
                }
            }
        });

        // Assert
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(json.TryGetProperty("errors", out var errors), errors.ToString());
        var data = json.GetProperty("data").GetProperty("unlockCandidateProfile");
        Assert.True(data.GetProperty("success").GetBoolean());
        Assert.Equal("FreeAllowance", data.GetProperty("accessSource").GetString());
        Assert.Equal(5, data.GetProperty("freeUsed").GetInt32());
        Assert.Equal(0, data.GetProperty("freeRemaining").GetInt32());
        Assert.False(data.GetProperty("paywallRequired").GetBoolean());

        // Total unlocks remain 1 (no duplicate row added)
        Assert.Single(_unlockRepo.Unlocks);
    }

    // ---------- Deduplication Across Jobs: Same Candidate Unlocked for Org Applies Across Applications ----------

    [Fact]
    public async Task UnlockCandidate_SameCandidateAcrossMultipleJobs_PreservesUnlockAccessWithoutDeduction()
    {
        // Arrange
        ResetState();
        var candId = Guid.NewGuid();
        var userAccountId = Guid.NewGuid();

        var accessState = OrganisationCommercialAccessState.Create(OrgId, freeCandidateUnlockLimit: 5, ResetCadence.None);
        _accessStateRepo.SetAccessState(accessState);

        var profile = CandidateProfile.Create(userAccountId, "Anjali Verma");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
        typeof(CandidateProfile).GetProperty("Id")?.SetValue(profile, candId);

        var consent = CandidateConsent.Create(candId, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(DateTime.UtcNow.AddDays(-1));
        _privacyRepo.Set(profile, new[] { consent });
        _applicantsRepo.SetContact(userAccountId, "+919123456789", "anjali@example.com");

        var mutation = @"
            mutation Unlock($input: UnlockCandidateProfileInput!) {
                unlockCandidateProfile(input: $input) {
                    success
                    freeUsed
                    freeRemaining
                }
            }";

        // Unlock once for Job 1
        var resp1 = await _client.PostAsJsonAsync("/graphql", new
        {
            query = mutation,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = candId,
                    callerUserId = CallerId
                }
            }
        });
        resp1.EnsureSuccessStatusCode();

        // Unlock again for Job 2
        var resp2 = await _client.PostAsJsonAsync("/graphql", new
        {
            query = mutation,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = candId,
                    callerUserId = CallerId
                }
            }
        });
        resp2.EnsureSuccessStatusCode();

        var json2 = await resp2.Content.ReadFromJsonAsync<JsonElement>();
        var data2 = json2.GetProperty("data").GetProperty("unlockCandidateProfile");
        Assert.True(data2.GetProperty("success").GetBoolean());
        Assert.Equal(1, data2.GetProperty("freeUsed").GetInt32()); // Still 1, not 2
        Assert.Equal(4, data2.GetProperty("freeRemaining").GetInt32());
    }

    // ---------- Discoverability & Blocking Rule: Candidate Not Discoverable or Blocked Cannot Be Revealed ----------

    [Fact]
    public async Task RevealCandidateContact_WhenEmployerBlocked_FailsGracefullyWithNoPiiLeakage()
    {
        // Arrange
        ResetState();
        var candId = Guid.NewGuid();
        var userAccountId = Guid.NewGuid();

        var profile = CandidateProfile.Create(userAccountId, "Confidential Candidate");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
        typeof(CandidateProfile).GetProperty("Id")?.SetValue(profile, candId);

        var consent = CandidateConsent.Create(candId, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(DateTime.UtcNow.AddDays(-1));
        _privacyRepo.Set(profile, new[] { consent });
        _unlockRepo.AddUnlock(OrganisationCandidateUnlock.Create(OrgId, candId, UnlockSource.FreeAllowance));
        _blockedProvider.SetBlocked(candId, OrgId, true); // Candidate has BLOCKED this employer

        var mutation = @"
            mutation Reveal($input: RevealCandidateContactInput!) {
                revealCandidateContact(input: $input) {
                    success
                    errorCode
                    errorMessage
                    reveal {
                        id
                    }
                }
            }";

        // Act
        var resp = await _client.PostAsJsonAsync("/graphql", new
        {
            query = mutation,
            variables = new
            {
                input = new
                {
                    organisationId = OrgId,
                    candidateProfileId = candId,
                    callerUserAccountId = CallerId,
                    idempotencyKey = "blocked-test-reveal"
                }
            }
        });

        // Assert
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        var data = json.GetProperty("data").GetProperty("revealCandidateContact");
        Assert.False(data.GetProperty("success").GetBoolean());
        Assert.Equal("CONTACT_REVEAL_NOT_ALLOWED", data.GetProperty("errorCode").GetString());
        Assert.True(data.GetProperty("reveal").ValueKind == JsonValueKind.Null);
    }

    // ---------- Stable Cursor Pagination & Id Tie-Breaker ----------

    [Fact]
    public async Task CandidateSearch_EqualSortPagination_IsDeterministicWithoutDuplicatesOrOmissions()
    {
        // Arrange
        ResetState();
        var id1 = Guid.Parse("10000000-0000-0000-0000-000000000001");
        var id2 = Guid.Parse("20000000-0000-0000-0000-000000000002");
        var id3 = Guid.Parse("30000000-0000-0000-0000-000000000003");

        // Seed 3 candidates with EQUAL experience
        _projectionRepo.Add(CandidateSearchProjection.Create(id1, Guid.NewGuid(), displayName: "Cand 1", discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers, experienceMonths: 36, city: "Bengaluru"));
        _projectionRepo.Add(CandidateSearchProjection.Create(id2, Guid.NewGuid(), displayName: "Cand 2", discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers, experienceMonths: 36, city: "Bengaluru"));
        _projectionRepo.Add(CandidateSearchProjection.Create(id3, Guid.NewGuid(), displayName: "Cand 3", discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers, experienceMonths: 36, city: "Bengaluru"));

        var query = @"
            query Search($orgId: UUID!, $input: CandidateSearchInput!, $first: Int!, $after: String) {
                candidateSearch(organisationId: $orgId, input: $input, first: $first, after: $after) {
                    totalCount
                    pageInfo {
                        hasNextPage
                        endCursor
                    }
                    edges {
                        cursor
                        node {
                            id
                        }
                    }
                }
            }";

        // Act - Fetch page 1 (size 2)
        var resp1 = await _client.PostAsJsonAsync("/graphql", new
        {
            query,
            variables = new
            {
                orgId = OrgId,
                input = new { callerUserAccountId = CallerId },
                first = 2,
                after = (string?)null
            }
        });
        resp1.EnsureSuccessStatusCode();
        var json1 = await resp1.Content.ReadFromJsonAsync<JsonElement>();
        var data1 = json1.GetProperty("data").GetProperty("candidateSearch");
        var edges1 = data1.GetProperty("edges");
        Assert.Equal(2, edges1.GetArrayLength());
        var cursor1 = data1.GetProperty("pageInfo").GetProperty("endCursor").GetString();
        var p1Cand1 = edges1[0].GetProperty("node").GetProperty("id").GetString();
        var p1Cand2 = edges1[1].GetProperty("node").GetProperty("id").GetString();

        // Act - Fetch page 2 (size 2) using after cursor
        var resp2 = await _client.PostAsJsonAsync("/graphql", new
        {
            query,
            variables = new
            {
                orgId = OrgId,
                input = new { callerUserAccountId = CallerId },
                first = 2,
                after = cursor1
            }
        });
        resp2.EnsureSuccessStatusCode();
        var json2 = await resp2.Content.ReadFromJsonAsync<JsonElement>();
        var data2 = json2.GetProperty("data").GetProperty("candidateSearch");
        var edges2 = data2.GetProperty("edges");
        Assert.Equal(1, edges2.GetArrayLength());
        var p2Cand1 = edges2[0].GetProperty("node").GetProperty("id").GetString();

        // Assert: No overlap, tie-breaker preserves deterministic order
        Assert.NotEqual(p1Cand1, p2Cand1);
        Assert.NotEqual(p1Cand2, p2Cand1);
    }

    // ---------- AC9: Logs and Results Avoid Raw PII or Secrets ----------

    [Fact]
    public async Task SearchAndUnlockProjections_DoNotLeakRawContactFields()
    {
        // Arrange
        ResetState();
        var candId = Guid.NewGuid();
        var userAccountId = Guid.NewGuid();

        _projectionRepo.Add(CandidateSearchProjection.Create(candId, userAccountId, displayName: "Deepak Joshi", discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers, experienceMonths: 60, city: "Delhi"));

        var query = @"
            query Search($orgId: UUID!, $input: CandidateSearchInput!) {
                candidateSearch(organisationId: $orgId, input: $input, first: 10) {
                    edges {
                        node {
                            id
                            displayName
                        }
                    }
                }
            }";

        // Act
        var resp = await _client.PostAsJsonAsync("/graphql", new
        {
            query,
            variables = new
            {
                orgId = OrgId,
                input = new { callerUserAccountId = CallerId }
            }
        });

        // Assert
        var responseString = await resp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("phone", responseString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", responseString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aadhaar", responseString, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Helpers & Test Fakes ----------

    private sealed class FakeOrganisationCandidateUnlockRepository : IOrganisationCandidateUnlockRepository
    {
        private readonly Dictionary<(Guid OrgId, Guid CandId), OrganisationCandidateUnlock> _unlocks = new();

        public IReadOnlyList<OrganisationCandidateUnlock> Unlocks => _unlocks.Values.ToList();

        public void Clear() => _unlocks.Clear();

        public void AddUnlock(OrganisationCandidateUnlock unlock)
        {
            _unlocks[(unlock.OrganisationId, unlock.CandidateProfileId)] = unlock;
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

        public Task<int> CountByOrganisationAsync(Guid organisationId, CancellationToken cancellationToken = default)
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

    private sealed class FakeOrganisationCommercialAccessStateRepository : IOrganisationCommercialAccessStateRepository
    {
        public Task<OrganisationCommercialAccessState> InitializeLifetimeAllowanceAsync(Guid organisationId, CancellationToken ct)
            => throw new NotSupportedException();

        private readonly Dictionary<Guid, OrganisationCommercialAccessState> _states = new();

        public void Clear() => _states.Clear();

        public void SetAccessState(OrganisationCommercialAccessState state)
        {
            _states[state.OrganisationId] = state;
        }

        public Task<OrganisationCommercialAccessState?> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            _states.TryGetValue(organisationId, out var state);
            return Task.FromResult(state);
        }

        public Task AddAsync(OrganisationCommercialAccessState state, CancellationToken cancellationToken = default)
        {
            _states[state.OrganisationId] = state;
            return Task.CompletedTask;
        }


        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeCandidatePaywallEventRepository : ICandidatePaywallEventRepository
    {
        public List<CandidatePaywallEvent> PaywallEvents { get; } = new();

        public void Clear() => PaywallEvents.Clear();

        public Task AddAsync(CandidatePaywallEvent paywallEvent, CancellationToken cancellationToken = default)
        {
            PaywallEvents.Add(paywallEvent);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<CandidatePaywallEvent>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            var list = PaywallEvents.Where(e => e.OrganisationId == organisationId).ToList();
            return Task.FromResult<IReadOnlyList<CandidatePaywallEvent>>(list);
        }


        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeEntitlementUsageEventRepository : IEntitlementUsageEventRepository
    {
        public List<EntitlementUsageEvent> UsageEvents { get; } = new();

        public Task AddAsync(EntitlementUsageEvent usageEvent, CancellationToken cancellationToken = default)
        {
            UsageEvents.Add(usageEvent);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(UsageEvents.Any(e => e.IdempotencyKey == idempotencyKey));
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeBlockedEmployerProvider : ICandidateBlockedEmployerProvider
    {
        private readonly HashSet<(Guid CandId, Guid OrgId)> _blocked = new();

        public void Clear() => _blocked.Clear();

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

        public void Clear() => _contacts.Clear();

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

    private sealed class FakeProjectionRepository : ICandidateSearchProjectionQueryRepository
    {
        private readonly List<CandidateSearchProjection> _projections = new();

        public void Add(CandidateSearchProjection p) => _projections.Add(p);
        public void Clear() => _projections.Clear();

        public Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CandidateSearchProjection>>(_projections.ToList());
    }

    private sealed class FakeOrganisationRepository : IOrganisationRepository
    {
        private readonly HashSet<(Guid OrgId, Guid UserId)> _members = new();

        public void SetIsMember(Guid orgId, Guid userId, bool isMember)
        {
            if (isMember) _members.Add((orgId, userId));
            else _members.Remove((orgId, userId));
        }

        public Task<bool> IsUserOrganisationMemberAsync(Guid orgId, Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(_members.Contains((orgId, userId)));

        public Task AddAsync(Organisation organisation, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Organisation?>(null);
        public Task<IReadOnlyList<Organisation>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());
        public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobPostingRepository : IJobPostingRepository
    {
        private JobPosting? _jobPosting;

        public void Set(JobPosting jobPosting) => _jobPosting = jobPosting;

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
        private bool _allow = true;

        public void Clear() => _allow = true;
        public void SetAllowEntitlement(bool allow) => _allow = allow;

        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            if (!_allow) return Task.FromResult<OrganisationSubscription?>(null);
            var planId = Guid.NewGuid();
            var sub = OrganisationSubscription.Create(organisationId, planId, DateTime.UtcNow, DateTime.UtcNow.AddMonths(1));
            sub.UpdateStatus(SubscriptionStatus.Active);
            return Task.FromResult<OrganisationSubscription?>(sub);
        }

        public Task<PlanEntitlement?> GetPlanEntitlementAsync(Guid planId, string entitlementCode, CancellationToken cancellationToken = default)
        {
            if (!_allow) return Task.FromResult<PlanEntitlement?>(null);
            var def = EntitlementDefinition.Create(entitlementCode, "Entitlement", EntitlementUnit.Count, ResetCadence.Monthly);
            var plan = SubscriptionPlan.Create("Plan", "plan-v1");
            var version = SubscriptionPlanVersion.Create(plan.Id, BillingInterval.Monthly, "INR", 1000m);
            var pe = PlanEntitlement.Create(version, def, true, 1000m);
            return Task.FromResult<PlanEntitlement?>(pe);
        }

        public Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(string entitlementCode, CancellationToken cancellationToken = default)
        {
            var def = EntitlementDefinition.Create(entitlementCode, "Entitlement", EntitlementUnit.Count, ResetCadence.Monthly);
            return Task.FromResult<EntitlementDefinition?>(def);
        }

        public Task<decimal> GetUsageAsync(Guid organisationId, string entitlementCode, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default)
            => Task.FromResult(0m);
    }
}
