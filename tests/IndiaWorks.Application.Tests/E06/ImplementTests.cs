using System.Reflection;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using Microsoft.Extensions.Logging;
using Xunit;

namespace IndiaWorks.Application.Tests.E06;

/// <summary>
/// Behaviour tests for IW8-122: the candidate's own progressive profile query, its completion
/// score and its missing recommended fields.
/// </summary>
public sealed class ImplementTests
{
    private static readonly Guid Caller = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherCaller = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ProfileId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid OtherProfileId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly DateTimeOffset Now = new(2026, 10, 12, 6, 0, 0, TimeSpan.Zero);

    private readonly InMemoryCandidateProfileQueryRepository _repository = new();
    private readonly ListLogger<GetMyCandidateProfileService> _logger = new();

    private GetMyCandidateProfileService CreateService() =>
        new(_repository, _logger, new FixedTimeProvider(Now));

    // ---------- AC1: own progressive profile, completion score, missing recommended fields ----------

    [Fact]
    public async Task GetAsync_FullyPopulatedProfile_ReturnsProfileWithScore100AndNoMissingFields()
    {
        var snapshot = FullyPopulatedSnapshot();
        _repository.Add(snapshot);

        var result = await CreateService().GetAsync(new GetMyCandidateProfileRequest(Caller));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(100, result.CompletionScore);
        Assert.Empty(result.MissingRecommendedFields);

        var profile = Assert.IsType<CandidateProfileView>(result.Profile);
        Assert.Equal(ProfileId, profile.ProfileId);
        Assert.Equal("Asha K", profile.DisplayName);
        Assert.Equal(CandidateDiscoverability.AppliedJobsOnly, profile.DiscoverabilityStatus);
        Assert.Equal(CandidateVisibilityStatus.Limited, profile.VisibilityStatus);

        // Progressive sections are all present in the returned read model.
        Assert.Single(profile.Occupations);
        Assert.True(profile.Occupations[0].IsPrimary);
        Assert.NotNull(profile.WorkPreference);
        Assert.Equal(WorkMode.Remote, Assert.Single(profile.WorkPreference!.PreferredWorkModes));
        Assert.Single(profile.LocationPreferences);
        Assert.Single(profile.Educations);
        Assert.Single(profile.Skills);
        Assert.Single(profile.Languages);
        Assert.Single(profile.Credentials);
        Assert.Single(profile.Assets);
        Assert.Single(profile.Consents);
    }

    [Fact]
    public async Task GetAsync_EmptyProgressiveProfile_ReturnsScoreZeroAndAllRecommendedFieldsMissing()
    {
        _repository.Add(MinimalSnapshot());

        var result = await CreateService().GetAsync(new GetMyCandidateProfileRequest(Caller));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(0, result.CompletionScore);
        Assert.Equal(
            CandidateProfileCompletionPolicy.RecommendedFields.Select(f => f.FieldCode),
            result.MissingRecommendedFields.Select(f => f.FieldCode));

        // A brand-new candidate still receives a usable progressive profile, not an error:
        // progressive onboarding must never be gated on a completed profile.
        var profile = Assert.IsType<CandidateProfileView>(result.Profile);
        Assert.Empty(profile.Occupations);
        Assert.Null(profile.WorkPreference);
        Assert.Empty(profile.Educations);
    }

    [Fact]
    public async Task GetAsync_PartialProfile_ReturnsDeterministicScoreAndMissingFieldList()
    {
        // Display name, primary occupation, one skill and one language are supplied: 4 of 10.
        _repository.Add(MinimalSnapshot() with
        {
            DisplayName = "Asha K",
            Occupations =
            [
                new CandidateOccupationSnapshot(Guid.NewGuid(), 7, null, true, true, 24, VerificationStatus.Unverified)
            ],
            Skills = [new CandidateSkillSnapshot(Guid.NewGuid(), 12, "ADVANCED", 24, null, VerificationStatus.Unverified)],
            Languages = [new CandidateLanguageSnapshot(Guid.NewGuid(), "EN", "FLUENT", null, null)]
        });

        var service = CreateService();

        var first = await service.GetAsync(new GetMyCandidateProfileRequest(Caller));
        var second = await service.GetAsync(new GetMyCandidateProfileRequest(Caller));

        Assert.True(first.IsSuccess, first.ErrorMessage);
        Assert.Equal(40, first.CompletionScore);
        Assert.Equal(
            [
                CandidateProfileCompletionPolicy.WorkPreference,
                CandidateProfileCompletionPolicy.LocationPreference,
                CandidateProfileCompletionPolicy.Education,
                CandidateProfileCompletionPolicy.Credential,
                CandidateProfileCompletionPolicy.Asset,
                CandidateProfileCompletionPolicy.ApplicationProcessingConsent
            ],
            first.MissingRecommendedFields.Select(f => f.FieldCode));

        // Repeated reads of the same profile are identical.
        Assert.Equal(first.CompletionScore, second.CompletionScore);
        Assert.Equal(
            first.MissingRecommendedFields.Select(f => f.FieldCode),
            second.MissingRecommendedFields.Select(f => f.FieldCode));

        // Every missing field carries an actionable label and hint for the profile UI.
        Assert.All(first.MissingRecommendedFields, field =>
        {
            Assert.False(string.IsNullOrWhiteSpace(field.FieldCode));
            Assert.False(string.IsNullOrWhiteSpace(field.Label));
            Assert.False(string.IsNullOrWhiteSpace(field.ActionHint));
        });
    }

    [Fact]
    public async Task GetAsync_SecondaryOnlyOccupation_DoesNotSatisfyPrimaryOccupation()
    {
        _repository.Add(MinimalSnapshot() with
        {
            Occupations =
            [
                new CandidateOccupationSnapshot(Guid.NewGuid(), 7, null, false, true, 24, VerificationStatus.Unverified)
            ]
        });

        var result = await CreateService().GetAsync(new GetMyCandidateProfileRequest(Caller));

        Assert.True(result.IsSuccess);
        Assert.Equal(0, result.CompletionScore);
        Assert.Contains(
            result.MissingRecommendedFields,
            field => field.FieldCode == CandidateProfileCompletionPolicy.PrimaryOccupation);
    }

    [Fact]
    public async Task GetAsync_EmptyWorkPreferenceRow_DoesNotSatisfyWorkPreference()
    {
        _repository.Add(MinimalSnapshot() with
        {
            WorkPreference = new CandidateWorkPreferenceSnapshot([], [], [], null, null, null, null, null)
        });

        var result = await CreateService().GetAsync(new GetMyCandidateProfileRequest(Caller));

        Assert.True(result.IsSuccess);
        Assert.Contains(
            result.MissingRecommendedFields,
            field => field.FieldCode == CandidateProfileCompletionPolicy.WorkPreference);
    }

    [Fact]
    public async Task GetAsync_WithdrawnOrExpiredApplicationConsent_DoesNotSatisfyConsentField()
    {
        _repository.Add(MinimalSnapshot() with
        {
            Consents =
            [
                new CandidateConsentSnapshot(
                    CandidateConsentPurpose.JobApplicationProcessing,
                    "v1",
                    CandidateConsentStatus.Withdrawn,
                    Now.UtcDateTime.AddDays(-10),
                    Now.UtcDateTime.AddDays(-1),
                    null),
                new CandidateConsentSnapshot(
                    CandidateConsentPurpose.JobApplicationProcessing,
                    "v1",
                    CandidateConsentStatus.Granted,
                    Now.UtcDateTime.AddDays(-30),
                    null,
                    Now.UtcDateTime.AddDays(-2))
            ]
        });

        var result = await CreateService().GetAsync(new GetMyCandidateProfileRequest(Caller));

        Assert.True(result.IsSuccess);
        Assert.Contains(
            result.MissingRecommendedFields,
            field => field.FieldCode == CandidateProfileCompletionPolicy.ApplicationProcessingConsent);
    }

    [Fact]
    public async Task GetAsync_ReturnsProgressiveCollectionsInDeterministicOrder()
    {
        var laterSkillId = 90L;
        var earlierSkillId = 10L;

        _repository.Add(MinimalSnapshot() with
        {
            Occupations =
            [
                new CandidateOccupationSnapshot(Guid.NewGuid(), 40, null, false, false, 1, VerificationStatus.Unverified),
                new CandidateOccupationSnapshot(Guid.NewGuid(), 5, null, true, true, 60, VerificationStatus.Verified)
            ],
            LocationPreferences =
            [
                new CandidateLocationPreferenceSnapshot(Guid.NewGuid(), Guid.NewGuid(), null, 3, false, null),
                new CandidateLocationPreferenceSnapshot(Guid.NewGuid(), Guid.NewGuid(), 25m, 1, true, true)
            ],
            Skills =
            [
                new CandidateSkillSnapshot(Guid.NewGuid(), laterSkillId, null, 1, null, VerificationStatus.Unverified),
                new CandidateSkillSnapshot(Guid.NewGuid(), earlierSkillId, null, 1, null, VerificationStatus.Unverified)
            ],
            Languages =
            [
                new CandidateLanguageSnapshot(Guid.NewGuid(), "TA", null, null, null),
                new CandidateLanguageSnapshot(Guid.NewGuid(), "EN", null, null, null)
            ]
        });

        var result = await CreateService().GetAsync(new GetMyCandidateProfileRequest(Caller));

        var profile = Assert.IsType<CandidateProfileView>(result.Profile);
        Assert.True(profile.Occupations[0].IsPrimary);
        Assert.Equal(5, profile.Occupations[0].RoleId);
        Assert.Equal([1, 3], profile.LocationPreferences.Select(p => p.Priority));
        Assert.Equal([earlierSkillId, laterSkillId], profile.Skills.Select(s => s.SkillId));
        Assert.Equal(["EN", "TA"], profile.Languages.Select(l => l.LanguageCode));
    }

    [Fact]
    public async Task GetAsync_ByExplicitProfileId_ReturnsOwnProfile()
    {
        _repository.Add(FullyPopulatedSnapshot());

        var result = await CreateService().GetAsync(
            new GetMyCandidateProfileRequest(Caller, CandidateProfileId: ProfileId, CorrelationId: "corr-1"));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(ProfileId, result.Profile!.ProfileId);
        Assert.Equal(100, result.CompletionScore);
    }

    // ---------- AC3: stable machine-readable authorization/validation codes ----------

    [Fact]
    public async Task GetAsync_EmptyCallerUserAccountId_ReturnsValidationFailed()
    {
        var result = await CreateService().GetAsync(new GetMyCandidateProfileRequest(Guid.Empty));

        Assert.False(result.IsSuccess);
        Assert.Equal(GetMyCandidateProfileErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Empty(result.MissingRecommendedFields);
    }

    [Fact]
    public async Task GetAsync_EmptyCandidateProfileId_ReturnsValidationFailed()
    {
        var result = await CreateService().GetAsync(
            new GetMyCandidateProfileRequest(Caller, CandidateProfileId: Guid.Empty));

        Assert.False(result.IsSuccess);
        Assert.Equal(GetMyCandidateProfileErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task GetAsync_OverlongCorrelationId_ReturnsValidationFailed()
    {
        var correlationId = new string('c', GetMyCandidateProfileService.MaxCorrelationIdLength + 1);

        var result = await CreateService().GetAsync(
            new GetMyCandidateProfileRequest(Caller, CorrelationId: correlationId));

        Assert.False(result.IsSuccess);
        Assert.Equal(GetMyCandidateProfileErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task GetAsync_ControlCharacterCorrelationId_ReturnsValidationFailed()
    {
        var result = await CreateService().GetAsync(
            new GetMyCandidateProfileRequest(Caller, CorrelationId: "corr\ninjected"));

        Assert.False(result.IsSuccess);
        Assert.Equal(GetMyCandidateProfileErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task GetAsync_NoProfileForCaller_ReturnsCandidateProfileNotFound()
    {
        var result = await CreateService().GetAsync(new GetMyCandidateProfileRequest(Caller));

        Assert.False(result.IsSuccess);
        Assert.Equal(GetMyCandidateProfileErrorCodes.CandidateProfileNotFound, result.ErrorCode);
        Assert.Null(result.Profile);
    }

    [Fact]
    public async Task GetAsync_AnotherCandidatesProfileId_ReturnsForbiddenWithoutProfilePayload()
    {
        _repository.Add(FullyPopulatedSnapshot() with { ProfileId = OtherProfileId, UserAccountId = OtherCaller });

        var result = await CreateService().GetAsync(
            new GetMyCandidateProfileRequest(Caller, CandidateProfileId: OtherProfileId));

        Assert.False(result.IsSuccess);
        Assert.Equal(GetMyCandidateProfileErrorCodes.Forbidden, result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Equal(0, result.CompletionScore);
        Assert.Empty(result.MissingRecommendedFields);
    }

    [Fact]
    public async Task GetAsync_CrossCandidateRead_IsNeverResolvedFromTheCallersOwnProfile()
    {
        // The caller owns a different profile; addressing someone else's id must still be denied
        // rather than silently falling back to the caller's own profile.
        _repository.Add(FullyPopulatedSnapshot());
        _repository.Add(MinimalSnapshot() with { ProfileId = OtherProfileId, UserAccountId = OtherCaller });

        var result = await CreateService().GetAsync(
            new GetMyCandidateProfileRequest(Caller, CandidateProfileId: OtherProfileId));

        Assert.False(result.IsSuccess);
        Assert.Equal(GetMyCandidateProfileErrorCodes.Forbidden, result.ErrorCode);
    }

    // ---------- AC2: no parallel domain concept, table or API operation ----------

    [Fact]
    public void QuerySlice_ReusesExistingDomainContractsAndIntroducesNoParallelConcept()
    {
        // Verification lifecycle is the canonical E02 enum, not a new one.
        Assert.Equal(
            typeof(IndiaWorks.Domain.E02.VerificationStatus),
            typeof(CandidateOccupationView).GetProperty(nameof(CandidateOccupationView.VerificationStatus))!.PropertyType);
        Assert.Equal(
            typeof(IndiaWorks.Domain.E02.VerificationStatus),
            typeof(CandidateEducationView).GetProperty(nameof(CandidateEducationView.VerificationStatus))!.PropertyType);

        // Preference and discoverability concepts reuse the canonical E05/E06 contracts.
        Assert.Equal(
            typeof(IndiaWorks.Domain.E05.EngagementMode),
            typeof(CandidateWorkPreferenceView).GetProperty(nameof(CandidateWorkPreferenceView.PreferredEngagementModes))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(IndiaWorks.Domain.E06.WorkMode),
            typeof(CandidateWorkPreferenceView).GetProperty(nameof(CandidateWorkPreferenceView.PreferredWorkModes))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(IndiaWorks.Domain.E06.CandidateDiscoverability),
            typeof(CandidateProfileView).GetProperty(nameof(CandidateProfileView.DiscoverabilityStatus))!.PropertyType);
        Assert.Equal(
            typeof(IndiaWorks.Domain.E06.CandidateProfileStatus),
            typeof(CandidateProfileView).GetProperty(nameof(CandidateProfileView.ProfileStatus))!.PropertyType);

        // The slice declares no EF entity type of its own: every public type in the feature
        // namespace is either a read-model record, a policy, an error-code holder or the service.
        var sliceTypes = typeof(GetMyCandidateProfileService).Assembly
            .GetTypes()
            .Where(type => type.Namespace == typeof(GetMyCandidateProfileService).Namespace)
            .ToList();

        Assert.NotEmpty(sliceTypes);
        Assert.All(sliceTypes, type =>
        {
            Assert.True(
                type.IsSealed || type.IsInterface || type.IsAbstract,
                $"{type.Name} must be sealed/abstract so it cannot become a parallel mutable domain concept.");
            Assert.DoesNotContain(
                type.GetProperties(),
                property => property.GetCustomAttribute<System.ComponentModel.DataAnnotations.KeyAttribute>() is not null);
        });

        // The persistence port is read-only: no write operation can be reused by accident.
        var portMethods = typeof(ICandidateProfileQueryRepository)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(method => method.Name)
            .ToList();

        Assert.Equal(["GetByIdAsync", "GetByUserAccountIdAsync"], portMethods.Order().ToList());
        Assert.All(portMethods, name =>
            Assert.DoesNotContain(
                new[] { "Add", "Save", "Update", "Delete", "Remove", "Create" },
                verb => name.Contains(verb, StringComparison.OrdinalIgnoreCase)));
    }

    // ---------- AC5: no sensitive value in the read projection or logs ----------

    [Fact]
    public void ReadModelTypes_ExposeNoRawCredentialOrContactMaterial()
    {
        var forbiddenFragments = new[] { "hash", "encrypted", "masked", "phone", "email", "aadhaar", "pan", "token" };

        foreach (var type in new[] { typeof(CandidateCredentialView), typeof(CandidateCredentialSnapshot) })
        {
            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            Assert.All(properties, property =>
                Assert.DoesNotContain(
                    forbiddenFragments,
                    fragment => property.Name.Contains(fragment, StringComparison.OrdinalIgnoreCase)));
        }

        // The credential projection reports only that a protected value exists.
        Assert.Contains(
            typeof(CandidateCredentialView).GetProperties(),
            property => property.Name == nameof(CandidateCredentialView.HasProtectedCredentialNumber)
                        && property.PropertyType == typeof(bool));
    }

    [Fact]
    public async Task GetAsync_LogsNoSensitiveContactIdentityOrCredentialValues()
    {
        const string displayName = "Asha SensitiveName";
        _repository.Add(FullyPopulatedSnapshot() with { DisplayName = displayName });

        var result = await CreateService().GetAsync(
            new GetMyCandidateProfileRequest(Caller, CorrelationId: "corr-safe"));

        Assert.True(result.IsSuccess);
        Assert.Equal(displayName, result.Profile!.DisplayName);

        var log = string.Join("\n", _logger.Messages);

        Assert.False(string.IsNullOrWhiteSpace(log));
        Assert.DoesNotContain(displayName, log, StringComparison.Ordinal);
        Assert.DoesNotContain(Caller.ToString(), log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(OtherCaller.ToString(), log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@", log, StringComparison.Ordinal);
        foreach (var fragment in new[] { "otp", "token", "aadhaar", "pan", "password", "credentialnumber" })
        {
            Assert.DoesNotContain(fragment, log, StringComparison.OrdinalIgnoreCase);
        }

        // The outcome and elapsed time are still observable, so failures stay diagnosable.
        Assert.Contains("GetMyCandidateProfile succeeded", log, StringComparison.Ordinal);
        Assert.Contains("elapsed", log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("completion", log, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAsync_DeniedRequest_LogsWarningWithStableOutcomeAndNoProfileData()
    {
        _repository.Add(FullyPopulatedSnapshot() with { ProfileId = OtherProfileId, UserAccountId = OtherCaller });

        var result = await CreateService().GetAsync(
            new GetMyCandidateProfileRequest(Caller, CandidateProfileId: OtherProfileId));

        Assert.Equal(GetMyCandidateProfileErrorCodes.Forbidden, result.ErrorCode);

        var log = string.Join("\n", _logger.Messages);
        Assert.Contains("denied", log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Asha K", log, StringComparison.Ordinal);
        Assert.DoesNotContain("@", log, StringComparison.Ordinal);
    }

    // ---------- Test data ----------

    private static CandidateProfileSnapshot MinimalSnapshot() =>
        new(
            ProfileId: ProfileId,
            UserAccountId: Caller,
            DisplayName: null,
            ProfileStatus: CandidateProfileStatus.Active,
            VisibilityStatus: CandidateVisibilityStatus.Limited,
            DiscoverabilityStatus: CandidateDiscoverability.AppliedJobsOnly,
            CreatedAt: Now.UtcDateTime.AddDays(-1),
            Occupations: [],
            WorkPreference: null,
            LocationPreferences: [],
            Educations: [],
            Skills: [],
            Languages: [],
            Credentials: [],
            Assets: [],
            Consents: []);

    private static CandidateProfileSnapshot FullyPopulatedSnapshot() =>
        MinimalSnapshot() with
        {
            DisplayName = "Asha K",
            Occupations =
            [
                new CandidateOccupationSnapshot(Guid.NewGuid(), 7, 3, true, true, 60, VerificationStatus.Verified)
            ],
            WorkPreference = new CandidateWorkPreferenceSnapshot(
                [EngagementMode.FullTime],
                [WorkMode.Remote],
                ["DAY"],
                25000m,
                40000m,
                30,
                DateOnly.FromDateTime(Now.UtcDateTime).AddDays(15),
                true),
            LocationPreferences =
            [
                new CandidateLocationPreferenceSnapshot(Guid.NewGuid(), Guid.NewGuid(), 25m, 1, true, true)
            ],
            Educations =
            [
                new CandidateEducationSnapshot(
                    Guid.NewGuid(), "GRADUATE", "BSC", "Computer Science", "Example Institute", 2019, true, VerificationStatus.Verified)
            ],
            Skills =
            [
                new CandidateSkillSnapshot(Guid.NewGuid(), 12, "ADVANCED", 60, null, VerificationStatus.Verified)
            ],
            Languages =
            [
                new CandidateLanguageSnapshot(Guid.NewGuid(), "EN", "FLUENT", "FLUENT", "FLUENT")
            ],
            Credentials =
            [
                new CandidateCredentialSnapshot(
                    Guid.NewGuid(),
                    4,
                    "State Licensing Board",
                    new DateOnly(2021, 4, 1),
                    new DateOnly(2031, 4, 1),
                    HasProtectedCredentialNumber: true,
                    VerificationStatus.Verified)
            ],
            Assets =
            [
                new CandidateAssetSnapshot(Guid.NewGuid(), 2, AssetOwnershipStatus.Owned, VerificationStatus.Unverified)
            ],
            Consents =
            [
                new CandidateConsentSnapshot(
                    CandidateConsentPurpose.JobApplicationProcessing,
                    "v1",
                    CandidateConsentStatus.Granted,
                    Now.UtcDateTime.AddDays(-20),
                    null,
                    null)
            ]
        };

    // ---------- Test doubles ----------

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryCandidateProfileQueryRepository : ICandidateProfileQueryRepository
    {
        private readonly List<CandidateProfileSnapshot> _profiles = [];

        public void Add(CandidateProfileSnapshot profile) => _profiles.Add(profile);

        public Task<CandidateProfileSnapshot?> GetByUserAccountIdAsync(
            Guid userAccountId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_profiles.FirstOrDefault(profile => profile.UserAccountId == userAccountId));

        public Task<CandidateProfileSnapshot?> GetByIdAsync(
            Guid candidateProfileId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_profiles.FirstOrDefault(profile => profile.ProfileId == candidateProfileId));
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
