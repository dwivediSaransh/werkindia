using System.Net.Http.Json;
using System.Net.Http.Headers;
using IndiaWorks.Application.Features.E01.Create;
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

public sealed class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Guid TestCallerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid TestProfileId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly RecordingAuditStore _audit = new();
    private readonly FakeCandidateProfileQueryRepository _queryRepo = new();
    private readonly FakeCandidateBasicsWriteRepository _basicsRepo = new();
    private readonly FakeCandidateStructuredCollectionsWriteRepository _collectionsRepo = new();
    private readonly FakeCandidateCredentialAssetPrivacyWriteRepository _privacyRepo = new();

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
                services.AddSingleton<IndiaWorks.Application.Features.E13.Create.IAdminAuditStore>(_audit);
                services.AddSingleton<ICandidateProfileQueryRepository>(_queryRepo);
                services.AddSingleton<ICandidateBasicsWriteRepository>(_basicsRepo);
                services.AddSingleton<ICandidateStructuredCollectionsWriteRepository>(_collectionsRepo);
                services.AddSingleton<ICandidateCredentialAssetPrivacyWriteRepository>(_privacyRepo);
            });
        });
        _client = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var token = jwt.CreateAccessToken(new CreateAccessTokenRequest(TestCallerId, Guid.NewGuid(), "Candidate"));
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

    }

    [Fact]
    public async Task MeCandidateProfile_Unauthenticated_ReturnsForbidden()
    {
        var request = new
        {
            query = @"query {
                meCandidateProfile {
                    isSuccess
                    errorCode
                    errorMessage
                }
            }"
        };

        var response = await _factory.CreateClient().PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("UNAUTHENTICATED", content.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task MeCandidateProfile_WithCallerId_ReturnsProfileAndCompletionScore()
    {
        var request = new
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
                    }}
                }}
            }}"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = content.GetProperty("data").GetProperty("meCandidateProfile");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal(10, data.GetProperty("completionScore").GetInt32());
        var profile = data.GetProperty("profile");
        Assert.Equal(TestProfileId.ToString(), profile.GetProperty("profileId").GetString());
        Assert.Equal("Asha Sharma", profile.GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task UpdateCandidateBasicsAndPreferences_Success()
    {
        var request = new
        {
            query = $@"mutation {{
                updateCandidateBasicsAndPreferences(input: {{
                    callerUserAccountId: ""{TestCallerId}"",
                    displayName: ""Asha K Sharma"",
                    willingToRelocate: true
                }}) {{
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

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = content.GetProperty("data").GetProperty("updateCandidateBasicsAndPreferences");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        var profile = data.GetProperty("profile");
        Assert.Equal("Asha K Sharma", profile.GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task UpdateCandidateStructuredCollections_Success()
    {
        var request = new
        {
            query = $@"mutation {{
                updateCandidateStructuredCollections(input: {{
                    callerUserAccountId: ""{TestCallerId}"",
                    skills: {{
                        upsert: [
                            {{ skillId: 101, proficiency: ""EXPERT"", experienceMonths: 36 }}
                        ]
                    }}
                }}) {{
                    isSuccess
                    profile {{
                        profileId
                        skills {{
                            skillId
                            proficiency
                            experienceMonths
                        }}
                    }}
                }}
            }}"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = content.GetProperty("data").GetProperty("updateCandidateStructuredCollections");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        var profile = data.GetProperty("profile");
        var skills = profile.GetProperty("skills");
        Assert.True(skills.GetArrayLength() > 0);
    }

    [Fact]
    public async Task UpdateCandidateCredentialsAssetsAndPrivacy_Success()
    {
        var request = new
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

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = content.GetProperty("data").GetProperty("updateCandidateCredentialsAssetsAndPrivacy");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        var profile = data.GetProperty("profile");
        Assert.Equal("SEARCHABLE_VERIFIED_EMPLOYERS", profile.GetProperty("discoverabilityStatus").GetString());
    }

    // --- In-memory fake test repositories ---

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SuppliedCallerCannotImpersonateAnotherAccount(bool authenticated)
    {
        using var client = authenticated ? _client : _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", TestCallerId.ToString());
        var supplied = authenticated ? Guid.NewGuid() : TestCallerId;
        var response = await client.PostAsJsonAsync("/graphql", new { query = $"query {{ aliasProfile: meCandidateProfile(callerUserAccountId: \"{supplied}\") {{ isSuccess }} }}" });
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(authenticated ? "FORBIDDEN" : "UNAUTHENTICATED", content.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task OrdinaryCandidateCannotReadPlatformModerationQueue()
    {
        var response = await _client.PostAsJsonAsync("/graphql", new { query = "query { jobModerationQueue { totalCount } }" });
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("FORBIDDEN", content.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());
    }

    private sealed class RecordingAuditStore : IndiaWorks.Application.Features.E13.Create.IAdminAuditStore
    {
        public readonly List<IndiaWorks.Application.Features.E13.Create.AdminAuditRecord> Records = [];
        public Task RecordAsync(IndiaWorks.Application.Features.E13.Create.AdminAuditRecord record, CancellationToken cancellationToken = default) { Records.Add(record); return Task.CompletedTask; }
    }

    private sealed class FakeCandidateProfileQueryRepository : ICandidateProfileQueryRepository
    {
        public Task<CandidateProfileSnapshot?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
        {
            if (userAccountId != TestCallerId) return Task.FromResult<CandidateProfileSnapshot?>(null);

            var snapshot = new CandidateProfileSnapshot(
                ProfileId: TestProfileId,
                UserAccountId: TestCallerId,
                DisplayName: "Asha Sharma",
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

    private sealed class FakeCandidateBasicsWriteRepository : ICandidateBasicsWriteRepository
    {
        private CandidateProfile? _profile;
        private CandidateWorkPreference? _workPreference;
        private readonly List<CandidateLocationPreference> _locations = [];

        public FakeCandidateBasicsWriteRepository()
        {
            _profile = CandidateProfile.Create(TestCallerId, "Asha Sharma");
        }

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

    private sealed class FakeCandidateStructuredCollectionsWriteRepository : ICandidateStructuredCollectionsWriteRepository
    {
        private readonly CandidateProfile _profile = CandidateProfile.Create(TestCallerId, "Asha Sharma");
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

    private sealed class FakeCandidateCredentialAssetPrivacyWriteRepository : ICandidateCredentialAssetPrivacyWriteRepository
    {
        private readonly CandidateProfile _profile = CandidateProfile.Create(TestCallerId, "Asha Sharma");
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
