using System.Reflection;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using Microsoft.Extensions.Logging;
using Xunit;

namespace IndiaWorks.Application.Tests.E06;

/// <summary>
/// Behaviour tests for IW8-123: patching a candidate's own basics and preferences (display name,
/// default location, work preferences and relocation) without requiring a full profile.
///
/// The in-memory write-port double stores the tracked domain entities directly, which mirrors how
/// an EF Core change tracker exposes an uncommitted mutation inside the unit of work. Every
/// persistence claim is therefore asserted through <c>SaveChangesCount</c>, which is the only way
/// state can actually be committed.
/// </summary>
public sealed class UpdateCandidateBasicsAndPreferencesTests
{
    private static readonly Guid Caller = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherCaller = Guid.Parse("99999999-9999-9999-9999-999999999999");
    private static readonly Guid OtherProfileId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid Bengaluru = Guid.Parse("aaaaaaa1-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    private static readonly Guid Pune = Guid.Parse("aaaaaaa2-aaaa-aaaa-aaaa-aaaaaaaaaaa2");

    private readonly InMemoryCandidateBasicsWriteRepository _repository = new();
    private readonly ListLogger<UpdateCandidateBasicsAndPreferencesService> _logger = new();

    public UpdateCandidateBasicsAndPreferencesTests()
    {
        _repository.AddGeography(Bengaluru);
        _repository.AddGeography(Pune);
    }

    private UpdateCandidateBasicsAndPreferencesService CreateService() =>
        new(_repository, _logger);

    // ---------- AC1: patch display name, default location, work preferences and relocation ----------

    [Fact]
    public async Task UpdateAsync_MinimalProfile_PatchesDisplayNameDefaultLocationWorkPreferencesAndRelocation()
    {
        // A brand-new candidate with no occupation, education, skill, credential or consent.
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set("Asha K"),
            WorkPreferences: PatchValue<CandidateWorkPreferencesPatch>.Set(new CandidateWorkPreferencesPatch(
                PreferredEngagementModes: [EngagementMode.FullTime, EngagementMode.Contract],
                PreferredWorkModes: [WorkMode.Remote, WorkMode.Hybrid],
                PreferredShiftTypeCodes: ["day", "night"],
                ExpectedMonthlyMin: 30000m,
                ExpectedMonthlyMax: 55000m,
                NoticePeriodDays: 30,
                AvailableFrom: new DateOnly(2026, 11, 15),
                WillingToRelocate: true)),
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Bengaluru, RadiusKm: 35.5m, WillingToRelocateHere: false))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var view = Assert.IsType<CandidateBasicsView>(result.Profile);
        Assert.Equal(profile.Id, view.ProfileId);
        Assert.Equal("Asha K", view.DisplayName);

        var preferences = Assert.IsType<CandidateWorkPreferenceView>(view.WorkPreference);
        Assert.Equal([EngagementMode.FullTime, EngagementMode.Contract], preferences.PreferredEngagementModes);
        Assert.Equal([WorkMode.Remote, WorkMode.Hybrid], preferences.PreferredWorkModes);
        Assert.Equal(["DAY", "NIGHT"], preferences.PreferredShiftTypeCodes);
        Assert.Equal(30000m, preferences.ExpectedMonthlyMin);
        Assert.Equal(55000m, preferences.ExpectedMonthlyMax);
        Assert.Equal(30, preferences.NoticePeriodDays);
        Assert.Equal(new DateOnly(2026, 11, 15), preferences.AvailableFrom);
        Assert.True(preferences.WillingToRelocate);

        var location = Assert.Single(view.LocationPreferences);
        Assert.Equal(Bengaluru, location.GeographyId);
        Assert.Equal(35.5m, location.RadiusKm);
        Assert.Equal(1, location.Priority);
        Assert.True(location.IsCurrentLocation);
        Assert.False(location.WillingToRelocateHere);

        // The patch is committed exactly once, and the same facts are persisted, not just projected.
        Assert.Equal(1, _repository.SaveChangesCount);
        Assert.Equal("Asha K", _repository.ProfileOf(profile.Id).DisplayName);
        Assert.Equal([EngagementMode.FullTime, EngagementMode.Contract],
            _repository.WorkPreferenceOf(profile.Id)!.PreferredEngagementModes);
        Assert.True(Assert.Single(_repository.LocationsOf(profile.Id)).IsCurrentLocation);
    }

    [Fact]
    public async Task UpdateAsync_OnlyDisplayName_LeavesPreferencesAndPrivacyStateUntouched()
    {
        var profile = _repository.AddProfile(Caller);
        profile.SetDiscoverability(CandidateDiscoverability.Private);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set("  Asha K  ")));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal("Asha K", result.Profile!.DisplayName);

        // No preference work happens when the patch does not mention it: progressive editing must
        // never create records the candidate did not ask for.
        Assert.Null(result.Profile.WorkPreference);
        Assert.Empty(result.Profile.LocationPreferences);
        Assert.Null(_repository.WorkPreferenceOf(profile.Id));
        Assert.Equal(1, _repository.SaveChangesCount);

        // Discoverability is a privacy decision owned elsewhere; this slice reports it and never
        // overrides it.
        Assert.Equal(CandidateDiscoverability.Private, result.Profile.DiscoverabilityStatus);
    }

    [Fact]
    public async Task UpdateAsync_OnlyRelocation_WithoutExistingWorkPreference_CreatesPreferenceRecord()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            WillingToRelocate: PatchValue<bool?>.Set(true)));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.True(result.Profile!.WorkPreference!.WillingToRelocate);

        // Relocation alone is patchable: no other preference data is required first.
        var persisted = Assert.IsType<CandidateWorkPreference>(_repository.WorkPreferenceOf(profile.Id));
        Assert.True(persisted.WillingToRelocate);
        Assert.Empty(persisted.PreferredWorkModes);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ExplicitRelocationPatch_OverridesRelocationCarriedByWorkPreferences()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            WorkPreferences: PatchValue<CandidateWorkPreferencesPatch>.Set(
                new CandidateWorkPreferencesPatch(WillingToRelocate: true)),
            WillingToRelocate: PatchValue<bool?>.Set(false)));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.False(result.Profile!.WorkPreference!.WillingToRelocate);
    }

    [Fact]
    public async Task UpdateAsync_RepeatedIdenticalPatch_IsIdempotent()
    {
        _repository.AddProfile(Caller);

        var request = new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set("Asha K"),
            WorkPreferences: PatchValue<CandidateWorkPreferencesPatch>.Set(
                new CandidateWorkPreferencesPatch(PreferredWorkModes: [WorkMode.Remote])),
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Bengaluru)));

        var service = CreateService();
        var first = await service.UpdateAsync(request);
        var second = await service.UpdateAsync(request);

        Assert.True(first.IsSuccess, first.ErrorMessage);
        Assert.True(second.IsSuccess, second.ErrorMessage);
        Assert.Equal(first.Profile!.DisplayName, second.Profile!.DisplayName);
        Assert.Equal(
            first.Profile.WorkPreference!.PreferredWorkModes,
            second.Profile.WorkPreference!.PreferredWorkModes);

        // Re-applying the same patch never duplicates the preference rows the unique indexes guard.
        Assert.Single(_repository.LocationsOf(first.Profile.ProfileId));
        Assert.Equal(2, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_DefaultLocationChange_DemotesPreviousDefaultLocation()
    {
        var profile = _repository.AddProfile(Caller);

        var service = CreateService();
        var first = await service.UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Bengaluru, RadiusKm: 25m))));

        Assert.True(first.IsSuccess, first.ErrorMessage);

        var second = await service.UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Pune, RadiusKm: 10m, WillingToRelocateHere: true))));

        Assert.True(second.IsSuccess, second.ErrorMessage);

        var locations = second.Profile!.LocationPreferences;
        Assert.Equal(2, locations.Count);
        Assert.Equal(Pune, locations.Single(l => l.IsCurrentLocation).GeographyId);
        Assert.Equal(Bengaluru, locations.Single(l => !l.IsCurrentLocation).GeographyId);

        // Exactly one default location per candidate, matching the IW8-121 filtered unique index.
        Assert.Single(_repository.LocationsOf(profile.Id), l => l.IsCurrentLocation);
    }

    [Fact]
    public async Task UpdateAsync_DefaultLocationRepeatedForSameGeography_UpdatesInPlaceWithoutDuplicateRow()
    {
        var profile = _repository.AddProfile(Caller);

        var service = CreateService();
        await service.UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Bengaluru, RadiusKm: 25m))));

        var result = await service.UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Bengaluru, RadiusKm: 60m, WillingToRelocateHere: true))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        // The UX_CandidateLocationPreferences_Profile_Geography unique index can never be violated.
        var location = Assert.Single(_repository.LocationsOf(profile.Id));
        Assert.Equal(Bengaluru, location.GeographyId);
        Assert.Equal(60m, location.RadiusKm);
        Assert.True(location.IsCurrentLocation);
        Assert.True(location.WillingToRelocateHere);
    }

    [Fact]
    public async Task UpdateAsync_ClearDefaultLocationAndPreferences_RemovesThem()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedWorkPreference(CandidateWorkPreference.Create(
            profile.Id, preferredWorkModes: [WorkMode.Remote]));
        _repository.SeedLocation(CandidateLocationPreference.Create(
            profile.Id, Bengaluru, radiusKm: 25m, isCurrentLocation: true));

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set(null),
            WorkPreferences: PatchValue<CandidateWorkPreferencesPatch>.Set(null),
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(null)));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Null(result.Profile!.DisplayName);
        Assert.Null(result.Profile.WorkPreference);

        // An explicit clear is a deliberate null, not an omission.
        Assert.Null(_repository.ProfileOf(profile.Id).DisplayName);
        Assert.Null(_repository.WorkPreferenceOf(profile.Id));
        Assert.False(Assert.Single(result.Profile.LocationPreferences).IsCurrentLocation);
        Assert.False(Assert.Single(_repository.LocationsOf(profile.Id)).IsCurrentLocation);
    }

    [Fact]
    public async Task UpdateAsync_ByExplicitProfileId_PatchesOwnProfile()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: profile.Id,
            DisplayName: PatchValue<string?>.Set("Asha K"),
            CorrelationId: "corr-1"));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(profile.Id, result.Profile!.ProfileId);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsProgressiveBasicsWithoutRequiringCompletion()
    {
        // The completion policy is advisory: a profile with nothing else filled in is still
        // patchable and returns a usable view.
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set("Asha K")));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var snapshot = new CandidateProfileSnapshot(
            ProfileId: profile.Id,
            UserAccountId: Caller,
            DisplayName: result.Profile!.DisplayName,
            ProfileStatus: result.Profile.ProfileStatus,
            VisibilityStatus: result.Profile.VisibilityStatus,
            DiscoverabilityStatus: result.Profile.DiscoverabilityStatus,
            CreatedAt: profile.CreatedAt,
            Occupations: [],
            WorkPreference: null,
            LocationPreferences: [],
            Educations: [],
            Skills: [],
            Languages: [],
            Credentials: [],
            Assets: [],
            Consents: []);

        // Completion stays advisory and never blocks the patch.
        Assert.True(CandidateProfileCompletionPolicy.CompletionScore(snapshot, DateTime.UtcNow) < 100);
        Assert.NotEmpty(CandidateProfileCompletionPolicy.MissingFields(snapshot, DateTime.UtcNow));
    }

    // ---------- AC3: stable machine-readable validation and authorization codes ----------

    [Fact]
    public async Task UpdateAsync_EmptyCallerUserAccountId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Guid.Empty,
            DisplayName: PatchValue<string?>.Set("Asha K")));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_EmptyCandidateProfileId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: Guid.Empty,
            DisplayName: PatchValue<string?>.Set("Asha K")));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_NoPatchField_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(
            new UpdateCandidateBasicsAndPreferencesRequest(CallerUserAccountId: Caller));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_OverlongCorrelationId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set("Asha K"),
            CorrelationId: new string('c', UpdateCandidateBasicsAndPreferencesService.MaxCorrelationIdLength + 1)));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_ControlCharacterCorrelationId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set("Asha K"),
            CorrelationId: "corr\ninjected"));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_NoProfileForCaller_ReturnsCandidateProfileNotFound()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set("Asha K")));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.CandidateProfileNotFound, result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_AnotherCandidatesProfileId_ReturnsForbiddenAndMutatesNothing()
    {
        var ownProfile = _repository.AddProfile(Caller);
        var otherProfile = _repository.AddProfile(OtherCaller, OtherProfileId);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: OtherProfileId,
            DisplayName: PatchValue<string?>.Set("Intruder"),
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Bengaluru))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.Forbidden, result.ErrorCode);
        Assert.Null(result.Profile);

        // Neither the addressed profile nor the caller's own profile is touched or committed.
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Null(_repository.ProfileOf(OtherProfileId).DisplayName);
        Assert.Empty(_repository.LocationsOf(OtherProfileId));
        Assert.Null(_repository.ProfileOf(ownProfile.Id).DisplayName);
    }

    [Fact]
    public async Task UpdateAsync_UnknownGeography_ReturnsGeographyNotFoundAndMutatesNothing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set("Asha K"),
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Guid.NewGuid()))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.GeographyNotFound, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.LocationsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_EmptyGeographyId_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Guid.Empty))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(-1)]
    public async Task UpdateAsync_NoticePeriodOutOfRange_ReturnsValidationFailedInsteadOfThrowing(int noticePeriodDays)
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            WorkPreferences: PatchValue<CandidateWorkPreferencesPatch>.Set(
                new CandidateWorkPreferencesPatch(NoticePeriodDays: noticePeriodDays))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ExpectedMonthlyMinAboveMax_ReturnsValidationFailedInsteadOfThrowing()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            WorkPreferences: PatchValue<CandidateWorkPreferencesPatch>.Set(
                new CandidateWorkPreferencesPatch(ExpectedMonthlyMin: 90000m, ExpectedMonthlyMax: 10000m))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_RadiusAboveDomainCeiling_ReturnsValidationFailedInsteadOfThrowing()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Bengaluru, RadiusKm: 501m))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_UnsupportedEngagementMode_ReturnsValidationFailedInsteadOfThrowing()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            WorkPreferences: PatchValue<CandidateWorkPreferencesPatch>.Set(
                new CandidateWorkPreferencesPatch(PreferredEngagementModes: [(EngagementMode)99]))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    // ---------- AC2: no parallel domain concept, table or API operation ----------

    [Fact]
    public void UpdateSlice_ReusesCanonicalDomainContractsAndIntroducesNoParallelConcept()
    {
        // The write slice mutates the canonical IW8-115/119 domain entities, not replacements.
        Assert.Equal(
            typeof(CandidateProfile),
            typeof(CandidateBasicsAggregate).GetProperty(nameof(CandidateBasicsAggregate.Profile))!.PropertyType);
        Assert.Equal(
            typeof(CandidateWorkPreference),
            typeof(CandidateBasicsAggregate).GetProperty(nameof(CandidateBasicsAggregate.WorkPreference))!.PropertyType);
        Assert.Equal(
            typeof(CandidateLocationPreference),
            typeof(CandidateBasicsAggregate).GetProperty(nameof(CandidateBasicsAggregate.LocationPreferences))!
                .PropertyType.GetGenericArguments()[0]);

        // Preference contracts reuse the canonical E05/E06 enums instead of parallel ones.
        Assert.Equal(
            typeof(EngagementMode),
            typeof(CandidateWorkPreferencesPatch)
                .GetProperty(nameof(CandidateWorkPreferencesPatch.PreferredEngagementModes))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(WorkMode),
            typeof(CandidateWorkPreferencesPatch)
                .GetProperty(nameof(CandidateWorkPreferencesPatch.PreferredWorkModes))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateDiscoverability),
            typeof(CandidateBasicsView).GetProperty(nameof(CandidateBasicsView.DiscoverabilityStatus))!.PropertyType);
        Assert.Equal(
            typeof(CandidateProfileStatus),
            typeof(CandidateBasicsView).GetProperty(nameof(CandidateBasicsView.ProfileStatus))!.PropertyType);

        // The view is built from the read views already published by IW8-122, so the two stories
        // cannot drift into two representations of the same profile facts.
        Assert.Equal(
            typeof(CandidateWorkPreferenceView),
            typeof(CandidateBasicsView).GetProperty(nameof(CandidateBasicsView.WorkPreference))!.PropertyType);
        Assert.Equal(
            typeof(CandidateLocationPreferenceView),
            typeof(CandidateBasicsView).GetProperty(nameof(CandidateBasicsView.LocationPreferences))!
                .PropertyType.GetGenericArguments()[0]);

        // No type in the slice can become a parallel mutable domain concept or a second EF entity.
        var sliceTypes = typeof(UpdateCandidateBasicsAndPreferencesService).Assembly
            .GetTypes()
            .Where(type => type.Namespace == typeof(UpdateCandidateBasicsAndPreferencesService).Namespace)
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
    }

    [Fact]
    public void UpdateSlice_WritePortCannotReachConceptsOwnedByOtherStories()
    {
        var portMethods = typeof(ICandidateBasicsWriteRepository)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(method => method.Name)
            .Order()
            .ToList();

        // The write surface is exactly the basics/preferences slice: no occupation, education,
        // skill, language, credential, asset, consent or discoverability mutation is reachable.
        Assert.Equal(
            [
                "AddLocationPreferenceAsync",
                "AddWorkPreferenceAsync",
                "GeographyExistsAsync",
                "GetByIdAsync",
                "GetByUserAccountIdAsync",
                "RemoveWorkPreferenceAsync",
                "SaveChangesAsync"
            ],
            portMethods);

        foreach (var forbidden in new[]
                 {
                     "Occupation", "Education", "Skill", "Language", "Credential", "Asset",
                     "Consent", "Discoverability", "Unlock", "Payment", "Subscription"
                 })
        {
            Assert.DoesNotContain(
                portMethods,
                name => name.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
        }

        // The request contract exposes no consent/discoverability/commercial field either.
        var requestProperties = typeof(UpdateCandidateBasicsAndPreferencesRequest)
            .GetProperties()
            .Select(property => property.Name)
            .ToList();

        foreach (var forbidden in new[]
                 {
                     "Consent", "Discoverability", "Unlock", "Payment", "Subscription", "Entitlement", "OrganisationId"
                 })
        {
            Assert.DoesNotContain(
                requestProperties,
                name => name.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
        }
    }

    // ---------- AC5: no sensitive value in the returned view or in logs ----------

    [Fact]
    public async Task UpdateAsync_Success_LogsNoSensitiveContactIdentityOrCredentialValues()
    {
        const string displayName = "Asha SensitiveName";
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            DisplayName: PatchValue<string?>.Set(displayName),
            WorkPreferences: PatchValue<CandidateWorkPreferencesPatch>.Set(
                new CandidateWorkPreferencesPatch(PreferredWorkModes: [WorkMode.Remote])),
            DefaultLocation: PatchValue<CandidateDefaultLocationPatch?>.Set(
                new CandidateDefaultLocationPatch(Bengaluru)),
            CorrelationId: "corr-safe"));

        Assert.True(result.IsSuccess, result.ErrorMessage);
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

        // The outcome, the applied fields and the elapsed time stay observable so a failed patch
        // remains diagnosable without exposing candidate data.
        Assert.Contains("UpdateCandidateBasicsAndPreferences succeeded", log, StringComparison.Ordinal);
        Assert.Contains("elapsed", log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("fields", log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("corr-safe", log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UpdateAsync_DeniedAndRejectedRequests_LogStableOutcomeAndNoProfileData()
    {
        const string displayName = "Asha SensitiveName";
        _repository.AddProfile(Caller);
        _repository.AddProfile(OtherCaller, OtherProfileId);

        var service = CreateService();

        var forbidden = await service.UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: OtherProfileId,
            DisplayName: PatchValue<string?>.Set(displayName)));

        var rejected = await service.UpdateAsync(new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: Caller,
            WorkPreferences: PatchValue<CandidateWorkPreferencesPatch>.Set(
                new CandidateWorkPreferencesPatch(NoticePeriodDays: 400))));

        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.Forbidden, forbidden.ErrorCode);
        Assert.Equal(UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed, rejected.ErrorCode);

        var log = string.Join("\n", _logger.Messages);

        Assert.Contains("denied", log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rejected", log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(displayName, log, StringComparison.Ordinal);
        Assert.DoesNotContain("@", log, StringComparison.Ordinal);
        Assert.DoesNotContain(Caller.ToString(), log, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Test doubles ----------

    private sealed class InMemoryCandidateBasicsWriteRepository : ICandidateBasicsWriteRepository
    {
        private readonly Dictionary<Guid, CandidateProfile> _profiles = [];
        private readonly Dictionary<Guid, CandidateWorkPreference> _workPreferences = [];
        private readonly Dictionary<Guid, List<CandidateLocationPreference>> _locations = [];
        private readonly HashSet<Guid> _geographies = [];

        public int SaveChangesCount { get; private set; }

        public CandidateProfile AddProfile(Guid userAccountId, Guid? profileId = null)
        {
            var profile = CandidateProfile.Create(userAccountId);

            // CandidateProfile.Create assigns its own id; tests that address a profile explicitly
            // pin the id through the entity's own property so no second identity exists.
            if (profileId.HasValue)
            {
                typeof(CandidateProfile)
                    .GetProperty(nameof(CandidateProfile.Id))!
                    .SetValue(profile, profileId.Value);
            }

            _profiles[profile.Id] = profile;
            _locations[profile.Id] = [];

            return profile;
        }

        public void AddGeography(Guid geographyId) => _geographies.Add(geographyId);

        public void SeedWorkPreference(CandidateWorkPreference preference) =>
            _workPreferences[preference.CandidateProfileId] = preference;

        public void SeedLocation(CandidateLocationPreference preference) =>
            _locations[preference.CandidateProfileId].Add(preference);

        public CandidateProfile ProfileOf(Guid profileId) => _profiles[profileId];

        public CandidateWorkPreference? WorkPreferenceOf(Guid profileId) =>
            _workPreferences.TryGetValue(profileId, out var preference) ? preference : null;

        public IReadOnlyList<CandidateLocationPreference> LocationsOf(Guid profileId) => _locations[profileId];

        public Task<CandidateBasicsAggregate?> GetByUserAccountIdAsync(
            Guid userAccountId,
            CancellationToken cancellationToken = default)
        {
            var profile = _profiles.Values.FirstOrDefault(p => p.UserAccountId == userAccountId);
            return Task.FromResult(profile is null ? null : Aggregate(profile));
        }

        public Task<CandidateBasicsAggregate?> GetByIdAsync(
            Guid candidateProfileId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_profiles.TryGetValue(candidateProfileId, out var profile) ? Aggregate(profile) : null);

        public Task<bool> GeographyExistsAsync(Guid geographyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_geographies.Contains(geographyId));

        public Task AddWorkPreferenceAsync(
            CandidateWorkPreference workPreference,
            CancellationToken cancellationToken = default)
        {
            _workPreferences[workPreference.CandidateProfileId] = workPreference;
            return Task.CompletedTask;
        }

        public Task RemoveWorkPreferenceAsync(
            CandidateWorkPreference workPreference,
            CancellationToken cancellationToken = default)
        {
            _workPreferences.Remove(workPreference.CandidateProfileId);
            return Task.CompletedTask;
        }

        public Task AddLocationPreferenceAsync(
            CandidateLocationPreference locationPreference,
            CancellationToken cancellationToken = default)
        {
            _locations[locationPreference.CandidateProfileId].Add(locationPreference);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCount++;
            return Task.CompletedTask;
        }

        private CandidateBasicsAggregate Aggregate(CandidateProfile profile)
        {
            _workPreferences.TryGetValue(profile.Id, out var workPreference);

            return new CandidateBasicsAggregate(profile, workPreference, [.. _locations[profile.Id]]);
        }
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
