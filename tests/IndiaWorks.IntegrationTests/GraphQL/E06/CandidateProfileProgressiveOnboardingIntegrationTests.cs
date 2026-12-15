using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E06;

public sealed class CandidateProfileProgressiveOnboardingIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Guid TestCallerId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid TestProfileId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly ProgressiveCandidateQueryRepository _queryRepo = new();
    private readonly ProgressiveCandidateBasicsWriteRepository _basicsRepo = new();
    private readonly ProgressiveCandidateStructuredCollectionsWriteRepository _collectionsRepo = new();
    private readonly ProgressiveCandidateCredentialAssetPrivacyWriteRepository _privacyRepo = new();

    public CandidateProfileProgressiveOnboardingIntegrationTests(WebApplicationFactory<Program> factory)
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
                services.AddSingleton<ICandidateProfileQueryRepository>(_queryRepo);
                services.AddSingleton<ICandidateBasicsWriteRepository>(_basicsRepo);
                services.AddSingleton<ICandidateStructuredCollectionsWriteRepository>(_collectionsRepo);
                services.AddSingleton<ICandidateCredentialAssetPrivacyWriteRepository>(_privacyRepo);
            });
        });
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task CandidateProfileProgressiveOnboarding_FullLifecycle_Succeeds()
    {
        // 1. Initial State: OTP candidate browses with empty profile
        var initialQuery = new
        {
            query = $@"query {{
                meCandidateProfile(callerUserAccountId: ""{TestCallerId}"") {{
                    isSuccess
                    completionScore
                    profile {{
                        profileId
                        displayName
                        profileStatus
                        discoverabilityStatus
                        occupations {{ roleId }}
                        skills {{ skillId }}
                    }}
                }}
            }}"
        };

        var initialResponse = await _client.PostAsJsonAsync("/graphql", initialQuery);
        initialResponse.EnsureSuccessStatusCode();

        var initialContent = await initialResponse.Content.ReadFromJsonAsync<JsonElement>();
        var initialData = initialContent.GetProperty("data").GetProperty("meCandidateProfile");
        Assert.True(initialData.GetProperty("isSuccess").GetBoolean());
        Assert.Equal(10, initialData.GetProperty("completionScore").GetInt32());
        var initialProfile = initialData.GetProperty("profile");
        Assert.Equal("APPLIED_JOBS_ONLY", initialProfile.GetProperty("discoverabilityStatus").GetString());
        Assert.Equal(0, initialProfile.GetProperty("occupations").GetArrayLength());
        Assert.Equal(0, initialProfile.GetProperty("skills").GetArrayLength());

        // 2. Progressive Update: Basics and Work Preferences
        var basicsMutation = new
        {
            query = $@"mutation {{
                updateCandidateBasicsAndPreferences(input: {{
                    callerUserAccountId: ""{TestCallerId}"",
                    displayName: ""Ramesh Kumar"",
                    willingToRelocate: true,
                    workPreferences: {{
                        preferredEngagementModes: [FULL_TIME],
                        expectedMonthlyMin: 25000,
                        expectedMonthlyMax: 35000
                    }}
                }}) {{
                    isSuccess
                    profile {{
                        profileId
                        displayName
                    }}
                }}
            }}"
        };

        var basicsResponse = await _client.PostAsJsonAsync("/graphql", basicsMutation);
        basicsResponse.EnsureSuccessStatusCode();

        var basicsContent = await basicsResponse.Content.ReadFromJsonAsync<JsonElement>();
        var basicsData = basicsContent.GetProperty("data").GetProperty("updateCandidateBasicsAndPreferences");
        Assert.True(basicsData.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Ramesh Kumar", basicsData.GetProperty("profile").GetProperty("displayName").GetString());

        // 3. Progressive Update: Occupations and Skills
        var collectionsMutation = new
        {
            query = $@"mutation {{
                updateCandidateStructuredCollections(input: {{
                    callerUserAccountId: ""{TestCallerId}"",
                    occupations: {{
                        upsert: [
                            {{ roleId: 101, isPrimary: true, isCurrent: true, experienceMonths: 36 }}
                        ]
                    }},
                    skills: {{
                        upsert: [
                            {{ skillId: 201, proficiency: ""ADVANCED"", experienceMonths: 36 }}
                        ]
                    }}
                }}) {{
                    isSuccess
                    profile {{
                        profileId
                        occupations {{ roleId }}
                        skills {{ skillId proficiency }}
                    }}
                }}
            }}"
        };

        var collectionsResponse = await _client.PostAsJsonAsync("/graphql", collectionsMutation);
        collectionsResponse.EnsureSuccessStatusCode();

        var collectionsContent = await collectionsResponse.Content.ReadFromJsonAsync<JsonElement>();
        var collectionsData = collectionsContent.GetProperty("data").GetProperty("updateCandidateStructuredCollections");
        Assert.True(collectionsData.GetProperty("isSuccess").GetBoolean());
        var profileWithCollections = collectionsData.GetProperty("profile");
        Assert.True(profileWithCollections.GetProperty("occupations").GetArrayLength() > 0);
        Assert.True(profileWithCollections.GetProperty("skills").GetArrayLength() > 0);

        // 4. Progressive Update: Discoverability & Notification Consent
        var privacyMutation = new
        {
            query = $@"mutation {{
                updateCandidateCredentialsAssetsAndPrivacy(input: {{
                    callerUserAccountId: ""{TestCallerId}"",
                    talentPoolPrivacy: {{
                        discoverability: SEARCHABLE_VERIFIED_EMPLOYERS,
                        grantTalentPoolConsent: true,
                        noticeVersion: ""2026.1""
                    }}
                }}) {{
                    isSuccess
                    profile {{
                        profileId
                        discoverabilityStatus
                    }}
                }}
            }}"
        };

        var privacyResponse = await _client.PostAsJsonAsync("/graphql", privacyMutation);
        privacyResponse.EnsureSuccessStatusCode();

        var privacyContent = await privacyResponse.Content.ReadFromJsonAsync<JsonElement>();
        var privacyData = privacyContent.GetProperty("data").GetProperty("updateCandidateCredentialsAssetsAndPrivacy");
        Assert.True(privacyData.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("SEARCHABLE_VERIFIED_EMPLOYERS", privacyData.GetProperty("profile").GetProperty("discoverabilityStatus").GetString());
    }

    [Fact]
    public async Task CandidateProfileProgressiveOnboarding_Unauthenticated_ReturnsForbidden()
    {
        var request = new
        {
            query = @"mutation {
                updateCandidateBasicsAndPreferences(input: {
                    displayName: ""Intruder""
                }) {
                    isSuccess
                    errorCode
                    errorMessage
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = content.GetProperty("data").GetProperty("updateCandidateBasicsAndPreferences");
        Assert.False(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("FORBIDDEN", data.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task CandidateProfileProgressiveOnboarding_DoesNotLeakSensitiveData()
    {
        var request = new
        {
            query = $@"query {{
                meCandidateProfile(callerUserAccountId: ""{TestCallerId}"") {{
                    isSuccess
                    profile {{
                        profileId
                        displayName
                    }}
                }}
            }}"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var rawString = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("token", rawString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", rawString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("otp", rawString, StringComparison.OrdinalIgnoreCase);
    }

    // --- Test Repository Implementations ---

    private sealed class ProgressiveCandidateQueryRepository : ICandidateProfileQueryRepository
    {
        public Task<CandidateProfileSnapshot?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
        {
            if (userAccountId != TestCallerId) return Task.FromResult<CandidateProfileSnapshot?>(null);

            var snapshot = new CandidateProfileSnapshot(
                ProfileId: TestProfileId,
                UserAccountId: TestCallerId,
                DisplayName: "Ramesh Kumar",
                ProfileStatus: CandidateProfileStatus.Active,
                VisibilityStatus: CandidateVisibilityStatus.Limited,
                DiscoverabilityStatus: CandidateDiscoverability.AppliedJobsOnly,
                CreatedAt: DateTime.UtcNow,
                Occupations: [],
                WorkPreference: null,
                LocationPreferences: [],
                Educations: [],
                Skills: [],
                Languages: [],
                Credentials: [],
                Assets: [],
                Consents: []);

            return Task.FromResult<CandidateProfileSnapshot?>(snapshot);
        }

        public Task<CandidateProfileSnapshot?> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            return GetByUserAccountIdAsync(TestCallerId, cancellationToken);
        }
    }

    private sealed class ProgressiveCandidateBasicsWriteRepository : ICandidateBasicsWriteRepository
    {
        private CandidateProfile? _profile = CandidateProfile.Create(TestCallerId, "Ramesh Kumar");
        private CandidateWorkPreference? _workPreference;
        private readonly List<CandidateLocationPreference> _locations = [];

        public Task<CandidateBasicsAggregate?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
        {
            if (userAccountId != TestCallerId || _profile == null) return Task.FromResult<CandidateBasicsAggregate?>(null);
            return Task.FromResult<CandidateBasicsAggregate?>(new CandidateBasicsAggregate(_profile, _workPreference, _locations));
        }

        public Task<CandidateBasicsAggregate?> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            if (candidateProfileId != TestProfileId || _profile == null) return Task.FromResult<CandidateBasicsAggregate?>(null);
            return Task.FromResult<CandidateBasicsAggregate?>(new CandidateBasicsAggregate(_profile, _workPreference, _locations));
        }

        public Task<bool> GeographyExistsAsync(Guid geographyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task AddWorkPreferenceAsync(CandidateWorkPreference workPreference, CancellationToken cancellationToken = default)
        {
            _workPreference = workPreference;
            return Task.CompletedTask;
        }

        public Task RemoveWorkPreferenceAsync(CandidateWorkPreference workPreference, CancellationToken cancellationToken = default)
        {
            _workPreference = null;
            return Task.CompletedTask;
        }

        public Task AddLocationPreferenceAsync(CandidateLocationPreference locationPreference, CancellationToken cancellationToken = default)
        {
            _locations.Add(locationPreference);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class ProgressiveCandidateStructuredCollectionsWriteRepository : ICandidateStructuredCollectionsWriteRepository
    {
        private readonly CandidateProfile _profile = CandidateProfile.Create(TestCallerId, "Ramesh Kumar");
        private readonly List<CandidateOccupation> _occupations = [];
        private readonly List<CandidateEducation> _educations = [];
        private readonly List<CandidateSkill> _skills = [];
        private readonly List<CandidateLanguage> _languages = [];

        public Task<CandidateStructuredCollectionsAggregate?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
        {
            if (userAccountId != TestCallerId) return Task.FromResult<CandidateStructuredCollectionsAggregate?>(null);
            return Task.FromResult<CandidateStructuredCollectionsAggregate?>(
                new CandidateStructuredCollectionsAggregate(_profile, _occupations, _educations, _skills, _languages));
        }

        public Task<CandidateStructuredCollectionsAggregate?> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            if (candidateProfileId != _profile.Id) return Task.FromResult<CandidateStructuredCollectionsAggregate?>(null);
            return Task.FromResult<CandidateStructuredCollectionsAggregate?>(
                new CandidateStructuredCollectionsAggregate(_profile, _occupations, _educations, _skills, _languages));
        }

        public Task<bool> RoleExistsAsync(long roleId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> SpecialisationBelongsToRoleAsync(long specialisationId, long roleId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> SkillExistsAsync(long skillId, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task AddOccupationAsync(CandidateOccupation occupation, CancellationToken cancellationToken = default)
        {
            _occupations.Add(occupation);
            return Task.CompletedTask;
        }

        public Task RemoveOccupationAsync(CandidateOccupation occupation, CancellationToken cancellationToken = default)
        {
            _occupations.Remove(occupation);
            return Task.CompletedTask;
        }

        public Task AddEducationAsync(CandidateEducation education, CancellationToken cancellationToken = default)
        {
            _educations.Add(education);
            return Task.CompletedTask;
        }

        public Task RemoveEducationAsync(CandidateEducation education, CancellationToken cancellationToken = default)
        {
            _educations.Remove(education);
            return Task.CompletedTask;
        }

        public Task AddSkillAsync(CandidateSkill skill, CancellationToken cancellationToken = default)
        {
            _skills.Add(skill);
            return Task.CompletedTask;
        }

        public Task RemoveSkillAsync(CandidateSkill skill, CancellationToken cancellationToken = default)
        {
            _skills.Remove(skill);
            return Task.CompletedTask;
        }

        public Task AddLanguageAsync(CandidateLanguage language, CancellationToken cancellationToken = default)
        {
            _languages.Add(language);
            return Task.CompletedTask;
        }

        public Task RemoveLanguageAsync(CandidateLanguage language, CancellationToken cancellationToken = default)
        {
            _languages.Remove(language);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class ProgressiveCandidateCredentialAssetPrivacyWriteRepository : ICandidateCredentialAssetPrivacyWriteRepository
    {
        private readonly CandidateProfile _profile = CandidateProfile.Create(TestCallerId, "Ramesh Kumar");
        private readonly List<CandidateCredential> _credentials = [];
        private readonly List<CandidateAsset> _assets = [];
        private readonly List<CandidateConsent> _consents = [];

        public Task<CandidateCredentialAssetPrivacyAggregate?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
        {
            if (userAccountId != TestCallerId) return Task.FromResult<CandidateCredentialAssetPrivacyAggregate?>(null);
            return Task.FromResult<CandidateCredentialAssetPrivacyAggregate?>(
                new CandidateCredentialAssetPrivacyAggregate(_profile, _credentials, _assets, _consents));
        }

        public Task<CandidateCredentialAssetPrivacyAggregate?> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            if (candidateProfileId != _profile.Id) return Task.FromResult<CandidateCredentialAssetPrivacyAggregate?>(null);
            return Task.FromResult<CandidateCredentialAssetPrivacyAggregate?>(
                new CandidateCredentialAssetPrivacyAggregate(_profile, _credentials, _assets, _consents));
        }

        public Task<bool> CredentialTypeExistsAsync(long credentialTypeId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> AssetTypeExistsAsync(long assetTypeId, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task AddCredentialAsync(CandidateCredential credential, CancellationToken cancellationToken = default)
        {
            _credentials.Add(credential);
            return Task.CompletedTask;
        }

        public Task RemoveCredentialAsync(CandidateCredential credential, CancellationToken cancellationToken = default)
        {
            _credentials.Remove(credential);
            return Task.CompletedTask;
        }

        public Task AddAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default)
        {
            _assets.Add(asset);
            return Task.CompletedTask;
        }

        public Task RemoveAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default)
        {
            _assets.Remove(asset);
            return Task.CompletedTask;
        }

        public Task AddConsentAsync(CandidateConsent consent, CancellationToken cancellationToken = default)
        {
            _consents.Add(consent);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
