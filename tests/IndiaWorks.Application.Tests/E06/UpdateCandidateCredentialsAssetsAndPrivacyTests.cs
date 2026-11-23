using System.Reflection;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;
using Microsoft.Extensions.Logging;
using Xunit;

namespace IndiaWorks.Application.Tests.E06;

/// <summary>
/// Behaviour tests for IW8-125: managing the candidate's own professional credentials and assets,
/// and the explicit talent-pool visibility consent that gates employer discoverability.
///
/// The in-memory write-port double stores the tracked domain entities directly, which mirrors how an
/// EF Core change tracker exposes uncommitted mutations inside the unit of work. Every persistence
/// claim is therefore asserted through <c>SaveChangesCount</c>, which is the only way state can
/// actually be committed.
/// </summary>
public sealed class UpdateCandidateCredentialsAssetsAndPrivacyTests
{
    private static readonly Guid Caller = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherCaller = Guid.Parse("99999999-9999-9999-9999-999999999999");
    private static readonly Guid OtherProfileId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly DateTimeOffset Now = new(2026, 10, 12, 6, 0, 0, TimeSpan.Zero);

    private const long DrivingLicenceType = 4;
    private const long NursingLicenceType = 9;
    private const long VehicleAssetType = 2;
    private const long ToolsAssetType = 5;
    private const string NoticeVersion = "2026-10";

    private readonly InMemoryCandidateCredentialAssetPrivacyWriteRepository _repository = new();
    private readonly MutableTimeProvider _clock = new(Now);
    private readonly ListLogger<UpdateCandidateCredentialsAssetsAndPrivacyService> _logger = new();

    public UpdateCandidateCredentialsAssetsAndPrivacyTests()
    {
        _repository.AddCredentialType(DrivingLicenceType);
        _repository.AddCredentialType(NursingLicenceType);
        _repository.AddAssetType(VehicleAssetType);
        _repository.AddAssetType(ToolsAssetType);
    }

    private UpdateCandidateCredentialsAssetsAndPrivacyService CreateService() =>
        new(_repository, _logger, _clock);

    // ---------- AC1: credentials and assets ----------

    [Fact]
    public async Task UpdateAsync_ReplaceCredentialsAndAssets_CreatesTheExactSetAndCommitsOnce()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(
                new CandidateCredentialInput(DrivingLicenceType, "State Transport Authority", new DateOnly(2021, 4, 1), new DateOnly(2031, 4, 1)))),
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType, AssetOwnershipStatus.Owned)))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var view = Assert.IsType<CandidateCredentialsAssetsAndPrivacyView>(result.Profile);
        Assert.Equal(profile.Id, view.ProfileId);

        var credential = Assert.Single(view.Credentials);
        Assert.Equal(DrivingLicenceType, credential.CredentialTypeId);
        Assert.Equal("State Transport Authority", credential.Issuer);
        Assert.Equal(new DateOnly(2021, 4, 1), credential.IssueDate);
        Assert.Equal(new DateOnly(2031, 4, 1), credential.ExpiryDate);
        Assert.False(credential.IsExpired);

        // Verification is never settable by a candidate self-service patch.
        Assert.Equal(VerificationStatus.Unverified, credential.VerificationStatus);

        // The projection reports only that no protected credential number is stored, never a value.
        Assert.False(credential.HasProtectedCredentialNumber);

        var asset = Assert.Single(view.Assets);
        Assert.Equal(VehicleAssetType, asset.AssetTypeId);
        Assert.Equal(AssetOwnershipStatus.Owned, asset.OwnershipStatus);
        Assert.Equal(VerificationStatus.Unverified, asset.VerificationStatus);

        // The whole patch is committed exactly once, and the same facts are persisted.
        Assert.Equal(1, _repository.SaveChangesCount);
        Assert.Single(_repository.CredentialsOf(profile.Id));
        Assert.Single(_repository.AssetsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_MergeUpsertAndRemove_UpdatesInPlaceAddsAndDeletesWithoutTouchingOthers()
    {
        var profile = _repository.AddProfile(Caller);
        var existingCredential = CandidateCredential.Create(profile.Id, DrivingLicenceType, "Old Authority");
        _repository.SeedCredential(existingCredential);
        _repository.SeedAsset(CandidateAsset.Create(profile.Id, VehicleAssetType, AssetOwnershipStatus.Owned));
        _repository.SeedAsset(CandidateAsset.Create(profile.Id, ToolsAssetType, AssetOwnershipStatus.Owned));

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(new CandidateCollectionPatch<CandidateCredentialInput, Guid>(
                Upsert:
                [
                    new CandidateCredentialInput(
                        DrivingLicenceType,
                        "New Authority",
                        new DateOnly(2022, 1, 1),
                        new DateOnly(2032, 1, 1),
                        existingCredential.Id),
                    new CandidateCredentialInput(NursingLicenceType, "Nursing Council")
                ])),
            Assets: Assets(new CandidateCollectionPatch<CandidateAssetInput, long>(
                Upsert: [new CandidateAssetInput(VehicleAssetType, AssetOwnershipStatus.Rental)],
                Remove: [ToolsAssetType]))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var view = result.Profile!;

        // The addressed credential was updated in place, not duplicated.
        Assert.Equal(2, view.Credentials.Count);
        var updated = view.Credentials.Single(c => c.Id == existingCredential.Id);
        Assert.Equal("New Authority", updated.Issuer);
        Assert.Equal(new DateOnly(2032, 1, 1), updated.ExpiryDate);
        Assert.Contains(view.Credentials, c => c.CredentialTypeId == NursingLicenceType);

        // Upsert changed ownership on the existing asset and Remove deleted the addressed one.
        var asset = Assert.Single(view.Assets);
        Assert.Equal(VehicleAssetType, asset.AssetTypeId);
        Assert.Equal(AssetOwnershipStatus.Rental, asset.OwnershipStatus);
        Assert.DoesNotContain(_repository.AssetsOf(profile.Id), a => a.AssetTypeId == ToolsAssetType);

        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ReplaceRemovesRecordsThatAreNotInTheSuppliedSet()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedCredential(CandidateCredential.Create(profile.Id, DrivingLicenceType));
        _repository.SeedCredential(CandidateCredential.Create(profile.Id, NursingLicenceType));
        _repository.SeedAsset(CandidateAsset.Create(profile.Id, VehicleAssetType));
        _repository.SeedAsset(CandidateAsset.Create(profile.Id, ToolsAssetType));

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(new CandidateCredentialInput(DrivingLicenceType, "Kept"))),
            Assets: Assets(Replace(new CandidateAssetInput(ToolsAssetType, AssetOwnershipStatus.Access)))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        // Replace is the exact set: the omitted credential and asset are gone, not left behind.
        var credential = Assert.Single(result.Profile!.Credentials);
        Assert.Equal(DrivingLicenceType, credential.CredentialTypeId);
        var asset = Assert.Single(result.Profile.Assets);
        Assert.Equal(ToolsAssetType, asset.AssetTypeId);
        Assert.Single(_repository.CredentialsOf(profile.Id));
        Assert.Single(_repository.AssetsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_ExplicitNullPatch_ClearsCredentialsAndAssets()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedCredential(CandidateCredential.Create(profile.Id, DrivingLicenceType));
        _repository.SeedAsset(CandidateAsset.Create(profile.Id, VehicleAssetType));

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: PatchValue<CandidateCollectionPatch<CandidateCredentialInput, Guid>>.Set(null),
            Assets: PatchValue<CandidateCollectionPatch<CandidateAssetInput, long>>.Set(null)));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Empty(result.Profile!.Credentials);
        Assert.Empty(result.Profile.Assets);
        Assert.Empty(_repository.CredentialsOf(profile.Id));
        Assert.Empty(_repository.AssetsOf(profile.Id));
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_UnpatchedSections_AreReportedUnchanged()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedCredential(CandidateCredential.Create(profile.Id, DrivingLicenceType, "Kept Authority"));
        _repository.SeedAsset(CandidateAsset.Create(profile.Id, VehicleAssetType));

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType, AssetOwnershipStatus.Rental)))));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal("Kept Authority", Assert.Single(result.Profile!.Credentials).Issuer);
        Assert.Equal(AssetOwnershipStatus.Rental, Assert.Single(result.Profile.Assets).OwnershipStatus);
    }

    [Fact]
    public async Task UpdateAsync_RepeatedIdenticalPatch_IsIdempotent()
    {
        var profile = _repository.AddProfile(Caller);

        var request = new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(new CandidateCredentialInput(DrivingLicenceType, "Authority"))),
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType))));

        var service = CreateService();
        var first = await service.UpdateAsync(request);
        var second = await service.UpdateAsync(request);

        Assert.True(first.IsSuccess, first.ErrorMessage);
        Assert.True(second.IsSuccess, second.ErrorMessage);

        // Re-applying the same patch never duplicates rows the unique indexes guard.
        Assert.Single(second.Profile!.Credentials);
        Assert.Single(second.Profile.Assets);
        Assert.Single(_repository.CredentialsOf(profile.Id));
        Assert.Single(_repository.AssetsOf(profile.Id));
        Assert.Equal(2, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_RemoveOfAnAbsentKey_IsANoOp()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(new CandidateCollectionPatch<CandidateAssetInput, long>(
                Upsert: [],
                Remove: [ToolsAssetType]))));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Empty(result.Profile!.Assets);
        Assert.Empty(_repository.AssetsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_ExpiredCredential_IsReportedAsExpired()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(
                new CandidateCredentialInput(DrivingLicenceType, "Authority", new DateOnly(2010, 1, 1), new DateOnly(2020, 1, 1))))));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.True(Assert.Single(result.Profile!.Credentials).IsExpired);
    }

    // ---------- AC1: explicit talent-pool visibility consent ----------

    [Fact]
    public async Task UpdateAsync_GrantingTalentPoolConsent_RecordsConsentAndMakesProfileSearchable()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var view = result.Profile!;
        Assert.Equal(CandidateDiscoverability.SearchableVerifiedEmployers, view.DiscoverabilityStatus);

        var consent = Assert.Single(view.Consents);
        Assert.Equal(CandidateConsentPurpose.TalentPoolDiscovery, consent.Purpose);
        Assert.Equal(NoticeVersion, consent.NoticeVersion);
        Assert.Equal(CandidateConsentStatus.Granted, consent.Status);
        Assert.Equal(Now.UtcDateTime, consent.GrantedAt);

        // The consent decision is persisted, and the canonical profile flag carries discoverability -
        // no parallel discoverability entity or table is created.
        Assert.Equal(1, _repository.SaveChangesCount);
        Assert.Single(_repository.ConsentsOf(profile.Id));
        Assert.Equal(CandidateDiscoverability.SearchableVerifiedEmployers, profile.DiscoverabilityStatus);
    }

    [Fact]
    public async Task UpdateAsync_GrantingConsentWhileStayingPrivate_KeepsTheProfilePrivate()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                Discoverability: CandidateDiscoverability.Private,
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        // Consent is granted, but an explicit private choice is never overridden by it.
        Assert.Equal(CandidateDiscoverability.Private, result.Profile!.DiscoverabilityStatus);
        Assert.Equal(CandidateConsentStatus.Granted, Assert.Single(result.Profile.Consents).Status);
    }

    [Fact]
    public async Task UpdateAsync_WithdrawingTalentPoolConsent_DemotesSearchabilityAndKeepsAuditableHistory()
    {
        var profile = _repository.AddProfile(Caller);

        var service = CreateService();

        var granted = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion))));

        var withdrawn = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(GrantTalentPoolConsent: false))));

        Assert.True(granted.IsSuccess, granted.ErrorMessage);
        Assert.True(withdrawn.IsSuccess, withdrawn.ErrorMessage);

        // Searchability fails closed once the consent is withdrawn.
        Assert.Equal(CandidateDiscoverability.AppliedJobsOnly, withdrawn.Profile!.DiscoverabilityStatus);

        // The consent record is mutated, never deleted, so the decision stays auditable.
        var consent = Assert.Single(withdrawn.Profile.Consents);
        Assert.Equal(CandidateConsentStatus.Withdrawn, consent.Status);
        Assert.Equal(Now.UtcDateTime, consent.GrantedAt);
        Assert.Equal(Now.UtcDateTime, consent.WithdrawnAt);
        Assert.Single(_repository.ConsentsOf(profile.Id));
        Assert.Equal(2, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ExplicitNullPrivacyPatch_WithdrawsConsentAndDemotesSearchability()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedConsent(GrantedConsent(profile.Id, NoticeVersion, Now.AddDays(-5)));
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: PatchValue<CandidateTalentPoolPrivacyPatch>.Set(null)));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(CandidateDiscoverability.AppliedJobsOnly, result.Profile!.DiscoverabilityStatus);
        Assert.Equal(CandidateConsentStatus.Withdrawn, Assert.Single(result.Profile.Consents).Status);
    }

    [Fact]
    public async Task UpdateAsync_RequestingSearchabilityWithoutConsent_ReturnsTalentPoolConsentRequiredAndMutatesNothing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                Discoverability: CandidateDiscoverability.SearchableVerifiedEmployers))));

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.TalentPoolConsentRequired,
            result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Equal(CandidateDiscoverability.AppliedJobsOnly, profile.DiscoverabilityStatus);
        Assert.Empty(_repository.ConsentsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_RequestingSearchabilityWhileWithdrawingConsentInTheSamePatch_IsRejected()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedConsent(GrantedConsent(profile.Id, NoticeVersion, Now.AddDays(-5)));

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                Discoverability: CandidateDiscoverability.SearchableVerifiedEmployers,
                GrantTalentPoolConsent: false))));

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.TalentPoolConsentRequired,
            result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_LapsedConsent_IsNeverTreatedAsActive()
    {
        var profile = _repository.AddProfile(Caller);

        var service = CreateService();

        var granted = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion,
                ConsentExpiresAt: Now.UtcDateTime.AddDays(10)))));

        Assert.True(granted.IsSuccess, granted.ErrorMessage);
        Assert.Equal(CandidateDiscoverability.SearchableVerifiedEmployers, granted.Profile!.DiscoverabilityStatus);

        // Once the consent expiry has passed, searchability fails closed rather than staying on.
        _clock.Advance(TimeSpan.FromDays(11));

        var reRequested = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                Discoverability: CandidateDiscoverability.SearchableVerifiedEmployers))));

        Assert.False(reRequested.IsSuccess);
        Assert.Equal(
            UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.TalentPoolConsentRequired,
            reRequested.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_GrantWithLapsedExpiry_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion,
                ConsentExpiresAt: Now.UtcDateTime.AddDays(-1)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_RegrantingAnExistingNoticeVersion_ReusesTheSameConsentRecord()
    {
        var profile = _repository.AddProfile(Caller);
        var service = CreateService();

        var first = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion))));

        var second = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion))));

        Assert.True(first.IsSuccess, first.ErrorMessage);
        Assert.True(second.IsSuccess, second.ErrorMessage);

        // One consent per purpose and notice version, which is exactly what
        // UX_CandidateConsents_Profile_Purpose_NoticeVersion enforces.
        Assert.Single(second.Profile!.Consents);
        Assert.Single(_repository.ConsentsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_GrantWithAValidFutureExpiry_IsAcceptedAndRecordsTheExpiry()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion,
                ConsentExpiresAt: Now.UtcDateTime.AddDays(5)))));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(Now.UtcDateTime.AddDays(5), Assert.Single(result.Profile!.Consents).ExpiresAt);
        Assert.Equal(CandidateDiscoverability.SearchableVerifiedEmployers, result.Profile.DiscoverabilityStatus);
    }

    [Fact]
    public async Task UpdateAsync_CredentialsAndPrivacyInOnePatch_CommitsBothInOneTransaction()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(new CandidateCredentialInput(DrivingLicenceType, "Authority"))),
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType))),
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion))));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Single(result.Profile!.Credentials);
        Assert.Single(result.Profile.Assets);
        Assert.Equal(CandidateDiscoverability.SearchableVerifiedEmployers, result.Profile.DiscoverabilityStatus);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    // ---------- AC3: stable machine-readable validation and authorization codes ----------

    [Fact]
    public async Task UpdateAsync_EmptyCallerUserAccountId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Guid.Empty,
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_EmptyCandidateProfileId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: Guid.Empty,
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_NoSectionSupplied_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(
            new UpdateCandidateCredentialsAssetsAndPrivacyRequest(CallerUserAccountId: Caller));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_OverlongCorrelationId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType))),
            CorrelationId: new string('c', UpdateCandidateCredentialsAssetsAndPrivacyService.MaxCorrelationIdLength + 1)));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_ControlCharacterCorrelationId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType))),
            CorrelationId: "corr\ninjected"));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_NoProfileForCaller_ReturnsCandidateProfileNotFound()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.CandidateProfileNotFound,
            result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_AnotherCandidatesProfileId_ReturnsForbiddenAndMutatesNothing()
    {
        var ownProfile = _repository.AddProfile(Caller);
        _repository.AddProfile(OtherCaller, OtherProfileId);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: OtherProfileId,
            Credentials: Credentials(Replace(new CandidateCredentialInput(DrivingLicenceType, "Authority"))),
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType))),
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.Forbidden, result.ErrorCode);
        Assert.Null(result.Profile);

        // Neither the addressed profile nor the caller's own profile is touched or committed.
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.CredentialsOf(OtherProfileId));
        Assert.Empty(_repository.AssetsOf(OtherProfileId));
        Assert.Empty(_repository.ConsentsOf(OtherProfileId));
        Assert.Empty(_repository.CredentialsOf(ownProfile.Id));
        Assert.Empty(_repository.AssetsOf(ownProfile.Id));
    }

    [Fact]
    public async Task UpdateAsync_ByExplicitProfileId_PatchesOwnProfile()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: profile.Id,
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType))),
            CorrelationId: "corr-1"));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(profile.Id, result.Profile!.ProfileId);
    }

    [Fact]
    public async Task UpdateAsync_UnknownCredentialType_ReturnsCredentialTypeNotFoundAndMutatesNothing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(new CandidateCredentialInput(999_999)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(
            UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.CredentialTypeNotFound,
            result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.CredentialsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_UnknownAssetType_ReturnsAssetTypeNotFoundAndMutatesNothing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(new CandidateAssetInput(999_999)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.AssetTypeNotFound, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.AssetsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_NonPositiveTaxonomyIds_ReturnValidationFailed()
    {
        _repository.AddProfile(Caller);

        var zeroCredentialType = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(new CandidateCredentialInput(0)))));
        var zeroAssetType = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(new CandidateAssetInput(0)))));
        var zeroRemoveKey = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(new CandidateCollectionPatch<CandidateAssetInput, long>(Upsert: [], Remove: [0]))));

        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, zeroCredentialType.ErrorCode);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, zeroAssetType.ErrorCode);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, zeroRemoveKey.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateKeysInOneRequest_ReturnValidationFailed()
    {
        _repository.AddProfile(Caller);

        var duplicateAssetType = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(
                new CandidateAssetInput(VehicleAssetType),
                new CandidateAssetInput(VehicleAssetType)))));
        var twoNewCredentials = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(
                new CandidateCredentialInput(DrivingLicenceType),
                new CandidateCredentialInput(NursingLicenceType)))));

        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, duplicateAssetType.ErrorCode);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, twoNewCredentials.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_CredentialIdNotOwnedByTheProfile_ReturnsValidationFailedAndMutatesNothing()
    {
        var ownProfile = _repository.AddProfile(Caller);
        var otherProfile = _repository.AddProfile(OtherCaller, OtherProfileId);
        var foreignCredential = CandidateCredential.Create(otherProfile.Id, DrivingLicenceType);
        _repository.SeedCredential(foreignCredential);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(new CandidateCredentialInput(DrivingLicenceType, Id: foreignCredential.Id)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.CredentialsOf(ownProfile.Id));

        // The credential owned by the other candidate is never touched.
        var foreign = Assert.Single(_repository.CredentialsOf(otherProfile.Id));
        Assert.Equal(foreignCredential.Id, foreign.Id);
        Assert.Null(foreign.Issuer);
    }

    [Fact]
    public async Task UpdateAsync_InvalidCredentialDates_ReturnValidationFailedInsteadOfThrowing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(new CandidateCredentialInput(
                DrivingLicenceType,
                "Authority",
                new DateOnly(2030, 1, 1),
                new DateOnly(2020, 1, 1))))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.CredentialsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_OverlongIssuer_ReturnsValidationFailedInsteadOfThrowing()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(
                new CandidateCredentialInput(DrivingLicenceType, new string('X', 201))))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ReplaceCombinedWithUpsert_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(new CandidateCollectionPatch<CandidateAssetInput, long>(
                Replace: [new CandidateAssetInput(VehicleAssetType)],
                Upsert: [new CandidateAssetInput(ToolsAssetType)]))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_EmptyMergePatch_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(new CandidateCollectionPatch<CandidateAssetInput, long>())));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_TooManyRecordsInOneCollection_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var tooMany = Enumerable
            .Range(0, UpdateCandidateCredentialsAssetsAndPrivacyService.MaxItemsPerCollection + 1)
            .Select(_ => new CandidateCredentialInput(DrivingLicenceType, Id: Guid.NewGuid()))
            .ToList();

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(new CandidateCollectionPatch<CandidateCredentialInput, Guid>(Replace: tooMany))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_GrantWithoutNoticeVersion_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: "   "))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_NoticeVersionWithoutAGrant_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                Discoverability: CandidateDiscoverability.AppliedJobsOnly,
                NoticeVersion: NoticeVersion))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_EmptyPrivacyPatch_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch())));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ExplicitPrivateDiscoverability_IsAlwaysAllowed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                Discoverability: CandidateDiscoverability.Private))));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(CandidateDiscoverability.Private, result.Profile!.DiscoverabilityStatus);
    }

    [Fact]
    public async Task UpdateAsync_FailedRequestAfterAValidOne_LeavesTheCommittedStateIntact()
    {
        var profile = _repository.AddProfile(Caller);
        var service = CreateService();

        var committed = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType, AssetOwnershipStatus.Rental)))));

        var rejected = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(new CandidateAssetInput(999_999)))));

        Assert.True(committed.IsSuccess, committed.ErrorMessage);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.AssetTypeNotFound, rejected.ErrorCode);

        // A rejected request never mutates or commits, so the earlier state is unchanged.
        Assert.Equal(1, _repository.SaveChangesCount);
        var asset = Assert.Single(_repository.AssetsOf(profile.Id));
        Assert.Equal(VehicleAssetType, asset.AssetTypeId);
        Assert.Equal(AssetOwnershipStatus.Rental, asset.OwnershipStatus);
    }

    // ---------- AC2: no parallel domain concept, table or API operation ----------

    [Fact]
    public void PrivacySlice_ReusesCanonicalDomainEntitiesAndPublishedReadViews()
    {
        // The write aggregate exposes the canonical IW8-118/120 domain entities, not replacements.
        Assert.Equal(
            typeof(CandidateProfile),
            typeof(CandidateCredentialAssetPrivacyAggregate)
                .GetProperty(nameof(CandidateCredentialAssetPrivacyAggregate.Profile))!.PropertyType);
        Assert.Equal(
            typeof(CandidateCredential),
            typeof(CandidateCredentialAssetPrivacyAggregate)
                .GetProperty(nameof(CandidateCredentialAssetPrivacyAggregate.Credentials))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateAsset),
            typeof(CandidateCredentialAssetPrivacyAggregate)
                .GetProperty(nameof(CandidateCredentialAssetPrivacyAggregate.Assets))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateConsent),
            typeof(CandidateCredentialAssetPrivacyAggregate)
                .GetProperty(nameof(CandidateCredentialAssetPrivacyAggregate.Consents))!
                .PropertyType.GetGenericArguments()[0]);

        // The response reuses the read views already published by IW8-122, so the write and read
        // stories cannot drift into two representations of the same facts.
        Assert.Equal(
            typeof(CandidateCredentialView),
            typeof(CandidateCredentialsAssetsAndPrivacyView)
                .GetProperty(nameof(CandidateCredentialsAssetsAndPrivacyView.Credentials))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateAssetView),
            typeof(CandidateCredentialsAssetsAndPrivacyView)
                .GetProperty(nameof(CandidateCredentialsAssetsAndPrivacyView.Assets))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateConsentView),
            typeof(CandidateCredentialsAssetsAndPrivacyView)
                .GetProperty(nameof(CandidateCredentialsAssetsAndPrivacyView.Consents))!
                .PropertyType.GetGenericArguments()[0]);

        // Discoverability and consent are the canonical E06 contracts, not a parallel concept.
        Assert.Equal(
            typeof(CandidateDiscoverability),
            typeof(CandidateCredentialsAssetsAndPrivacyView)
                .GetProperty(nameof(CandidateCredentialsAssetsAndPrivacyView.DiscoverabilityStatus))!.PropertyType);
        Assert.Equal(
            typeof(CandidateDiscoverability),
            Nullable.GetUnderlyingType(
                typeof(CandidateTalentPoolPrivacyPatch)
                    .GetProperty(nameof(CandidateTalentPoolPrivacyPatch.Discoverability))!.PropertyType));
        Assert.Equal(
            typeof(CandidateConsentPurpose),
            typeof(CandidateConsentView).GetProperty(nameof(CandidateConsentView.Purpose))!.PropertyType);
        Assert.Equal(
            typeof(CandidateConsentStatus),
            typeof(CandidateConsentView).GetProperty(nameof(CandidateConsentView.Status))!.PropertyType);
        Assert.Equal(
            typeof(AssetOwnershipStatus),
            typeof(CandidateAssetView).GetProperty(nameof(CandidateAssetView.OwnershipStatus))!.PropertyType);
        Assert.Equal(
            typeof(VerificationStatus),
            typeof(CandidateCredentialView).GetProperty(nameof(CandidateCredentialView.VerificationStatus))!.PropertyType);

        // Verification and protected credential material are never settable through this slice.
        foreach (var inputType in new[]
                 {
                     typeof(CandidateCredentialInput), typeof(CandidateAssetInput),
                     typeof(CandidateTalentPoolPrivacyPatch)
                 })
        {
            Assert.DoesNotContain(
                inputType.GetProperties(),
                property => property.Name.Contains("Verification", StringComparison.OrdinalIgnoreCase));
        }

        foreach (var forbidden in new[] { "Hash", "Encrypted", "MaskedDisplay", "CredentialNumber" })
        {
            Assert.DoesNotContain(
                typeof(CandidateCredentialInput).GetProperties(),
                property => property.Name.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
        }

        // No type in the slice can become a parallel mutable domain concept or a second EF entity.
        var sliceTypes = typeof(UpdateCandidateCredentialsAssetsAndPrivacyService).Assembly
            .GetTypes()
            .Where(type => type.Namespace == typeof(UpdateCandidateCredentialsAssetsAndPrivacyService).Namespace)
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
    public void PrivacySlice_WritePortCannotReachConceptsOwnedByOtherStories()
    {
        var portMethods = typeof(ICandidateCredentialAssetPrivacyWriteRepository)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(method => method.Name)
            .Order()
            .ToList();

        // The write surface is exactly the credentials/assets/talent-pool-privacy slice: no
        // occupation, education, skill, language, preference or commercial mutation is reachable.
        Assert.Equal(
            [
                "AddAssetAsync",
                "AddConsentAsync",
                "AddCredentialAsync",
                "AssetTypeExistsAsync",
                "CredentialTypeExistsAsync",
                "GetByIdAsync",
                "GetByUserAccountIdAsync",
                "RemoveAssetAsync",
                "RemoveCredentialAsync",
                "SaveChangesAsync"
            ],
            portMethods);

        foreach (var forbidden in new[]
                 {
                     "Occupation", "Education", "Skill", "Language", "WorkPreference",
                     "LocationPreference", "Unlock", "Payment", "Subscription", "Entitlement"
                 })
        {
            Assert.DoesNotContain(
                portMethods,
                name => name.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
        }

        // The request contract exposes no other story's field either.
        var requestProperties = typeof(UpdateCandidateCredentialsAssetsAndPrivacyRequest)
            .GetProperties()
            .Select(property => property.Name)
            .ToList();

        foreach (var forbidden in new[]
                 {
                     "Occupation", "Education", "Skill", "Language", "WorkPreference",
                     "LocationPreference", "Unlock", "Payment", "Subscription", "Entitlement",
                     "OrganisationId", "DisplayName"
                 })
        {
            Assert.DoesNotContain(
                requestProperties,
                name => name.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
        }
    }

    // ---------- AC5: no sensitive value in the returned view or in logs ----------

    [Fact]
    public async Task UpdateAsync_Success_LogsNoIssuerAccountIdOrCredentialMaterial()
    {
        const string issuer = "Asha Sensitive Licensing Board";
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Credentials: Credentials(Replace(new CandidateCredentialInput(DrivingLicenceType, issuer))),
            Assets: Assets(Replace(new CandidateAssetInput(VehicleAssetType))),
            TalentPoolPrivacy: Privacy(new CandidateTalentPoolPrivacyPatch(
                GrantTalentPoolConsent: true,
                NoticeVersion: NoticeVersion)),
            CorrelationId: "corr-safe"));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(issuer, Assert.Single(result.Profile!.Credentials).Issuer);

        var log = string.Join("\n", _logger.Messages);

        Assert.False(string.IsNullOrWhiteSpace(log));
        Assert.DoesNotContain(issuer, log, StringComparison.Ordinal);
        Assert.DoesNotContain(Caller.ToString(), log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(OtherCaller.ToString(), log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@", log, StringComparison.Ordinal);
        foreach (var fragment in new[] { "otp", "token", "aadhaar", "pan", "password", "credentialnumber", "hash" })
        {
            Assert.DoesNotContain(fragment, log, StringComparison.OrdinalIgnoreCase);
        }

        // The outcome, the patched sections and the elapsed time stay observable so a failed patch
        // remains diagnosable without exposing candidate data.
        Assert.Contains("UpdateCandidateCredentialsAssetsAndPrivacy succeeded", log, StringComparison.Ordinal);
        Assert.Contains("elapsed", log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Credentials", log, StringComparison.Ordinal);
        Assert.Contains("TalentPoolPrivacy", log, StringComparison.Ordinal);
        Assert.Contains("corr-safe", log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UpdateAsync_DeniedAndRejectedRequests_LogStableOutcomeAndNoProfileData()
    {
        const string issuer = "Asha Sensitive Licensing Board";
        _repository.AddProfile(Caller);
        _repository.AddProfile(OtherCaller, OtherProfileId);

        var service = CreateService();

        var forbidden = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: OtherProfileId,
            Credentials: Credentials(Replace(new CandidateCredentialInput(DrivingLicenceType, issuer)))));

        var rejected = await service.UpdateAsync(new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: Caller,
            Assets: Assets(Replace(new CandidateAssetInput(999_999)))));

        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.Forbidden, forbidden.ErrorCode);
        Assert.Equal(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.AssetTypeNotFound, rejected.ErrorCode);

        var log = string.Join("\n", _logger.Messages);

        Assert.Contains("denied", log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rejected", log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(issuer, log, StringComparison.Ordinal);
        Assert.DoesNotContain("@", log, StringComparison.Ordinal);
        Assert.DoesNotContain(Caller.ToString(), log, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Test data helpers ----------

    private static PatchValue<CandidateCollectionPatch<CandidateCredentialInput, Guid>> Credentials(
        CandidateCollectionPatch<CandidateCredentialInput, Guid> patch) =>
        PatchValue<CandidateCollectionPatch<CandidateCredentialInput, Guid>>.Set(patch);

    private static PatchValue<CandidateCollectionPatch<CandidateAssetInput, long>> Assets(
        CandidateCollectionPatch<CandidateAssetInput, long> patch) =>
        PatchValue<CandidateCollectionPatch<CandidateAssetInput, long>>.Set(patch);

    private static PatchValue<CandidateTalentPoolPrivacyPatch> Privacy(CandidateTalentPoolPrivacyPatch patch) =>
        PatchValue<CandidateTalentPoolPrivacyPatch>.Set(patch);

    // Typed Replace overloads: a whole-collection replacement must be unambiguous about which
    // collection (and therefore which merge key type) it targets.
    private static CandidateCollectionPatch<CandidateCredentialInput, Guid>
        Replace(params CandidateCredentialInput[] items) =>
        new(Replace: items);

    private static CandidateCollectionPatch<CandidateAssetInput, long>
        Replace(params CandidateAssetInput[] items) =>
        new(Replace: items);

    private static CandidateConsent GrantedConsent(Guid profileId, string noticeVersion, DateTimeOffset grantedAt)
    {
        var consent = CandidateConsent.Create(profileId, CandidateConsentPurpose.TalentPoolDiscovery, noticeVersion);
        consent.Grant(grantedAt.UtcDateTime);
        return consent;
    }

    // ---------- Test doubles ----------

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }

    private sealed class InMemoryCandidateCredentialAssetPrivacyWriteRepository
        : ICandidateCredentialAssetPrivacyWriteRepository
    {
        private readonly Dictionary<Guid, CandidateProfile> _profiles = [];
        private readonly Dictionary<Guid, List<CandidateCredential>> _credentials = [];
        private readonly Dictionary<Guid, List<CandidateAsset>> _assets = [];
        private readonly Dictionary<Guid, List<CandidateConsent>> _consents = [];
        private readonly HashSet<long> _credentialTypes = [];
        private readonly HashSet<long> _assetTypes = [];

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
            _credentials[profile.Id] = [];
            _assets[profile.Id] = [];
            _consents[profile.Id] = [];

            return profile;
        }

        public void AddCredentialType(long credentialTypeId) => _credentialTypes.Add(credentialTypeId);

        public void AddAssetType(long assetTypeId) => _assetTypes.Add(assetTypeId);

        public void SeedCredential(CandidateCredential credential) =>
            _credentials[credential.CandidateProfileId].Add(credential);

        public void SeedAsset(CandidateAsset asset) => _assets[asset.CandidateProfileId].Add(asset);

        public void SeedConsent(CandidateConsent consent) => _consents[consent.CandidateProfileId].Add(consent);

        public IReadOnlyList<CandidateCredential> CredentialsOf(Guid profileId) => _credentials[profileId];

        public IReadOnlyList<CandidateAsset> AssetsOf(Guid profileId) => _assets[profileId];

        public IReadOnlyList<CandidateConsent> ConsentsOf(Guid profileId) => _consents[profileId];

        public Task<CandidateCredentialAssetPrivacyAggregate?> GetByUserAccountIdAsync(
            Guid userAccountId,
            CancellationToken cancellationToken = default)
        {
            var profile = _profiles.Values.FirstOrDefault(p => p.UserAccountId == userAccountId);
            return Task.FromResult(profile is null ? null : Aggregate(profile));
        }

        public Task<CandidateCredentialAssetPrivacyAggregate?> GetByIdAsync(
            Guid candidateProfileId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                _profiles.TryGetValue(candidateProfileId, out var profile) ? Aggregate(profile) : null);

        public Task<bool> CredentialTypeExistsAsync(
            long credentialTypeId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_credentialTypes.Contains(credentialTypeId));

        public Task<bool> AssetTypeExistsAsync(long assetTypeId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_assetTypes.Contains(assetTypeId));

        public Task AddCredentialAsync(
            CandidateCredential credential,
            CancellationToken cancellationToken = default)
        {
            _credentials[credential.CandidateProfileId].Add(credential);
            return Task.CompletedTask;
        }

        public Task RemoveCredentialAsync(
            CandidateCredential credential,
            CancellationToken cancellationToken = default)
        {
            _credentials[credential.CandidateProfileId].Remove(credential);
            return Task.CompletedTask;
        }

        public Task AddAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default)
        {
            _assets[asset.CandidateProfileId].Add(asset);
            return Task.CompletedTask;
        }

        public Task RemoveAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default)
        {
            _assets[asset.CandidateProfileId].Remove(asset);
            return Task.CompletedTask;
        }

        public Task AddConsentAsync(CandidateConsent consent, CancellationToken cancellationToken = default)
        {
            _consents[consent.CandidateProfileId].Add(consent);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCount++;
            return Task.CompletedTask;
        }

        private CandidateCredentialAssetPrivacyAggregate Aggregate(CandidateProfile profile) =>
            new(
                profile,
                [.. _credentials[profile.Id]],
                [.. _assets[profile.Id]],
                [.. _consents[profile.Id]]);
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
