using System.Reflection;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;
using Microsoft.Extensions.Logging;
using Xunit;

namespace IndiaWorks.Application.Tests.E06;

/// <summary>
/// Behaviour tests for IW8-124: replacing/merging a candidate's own occupations, education, skills
/// and languages, including validation and the one-primary occupation invariant.
///
/// The in-memory write-port double stores the tracked domain entities directly, which mirrors how
/// an EF Core change tracker exposes uncommitted mutations inside the unit of work. Every
/// persistence claim is therefore asserted through <c>SaveChangesCount</c>, which is the only way
/// state can actually be committed.
/// </summary>
public sealed class UpdateCandidateStructuredCollectionsTests
{
    private static readonly Guid Caller = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherCaller = Guid.Parse("99999999-9999-9999-9999-999999999999");
    private static readonly Guid OtherProfileId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private const long DriverRole = 7;
    private const long NurseRole = 11;
    private const long DriverSpecialisation = 3;
    private const long UnrelatedSpecialisation = 4;
    private const long ForkliftSkill = 12;
    private const long FirstAidSkill = 15;

    private readonly InMemoryCandidateStructuredCollectionsWriteRepository _repository = new();
    private readonly ListLogger<UpdateCandidateStructuredCollectionsService> _logger = new();

    public UpdateCandidateStructuredCollectionsTests()
    {
        _repository.AddRole(DriverRole);
        _repository.AddRole(NurseRole);
        _repository.AddSpecialisation(DriverSpecialisation, DriverRole);
        _repository.AddSpecialisation(UnrelatedSpecialisation, NurseRole);
        _repository.AddSkill(ForkliftSkill);
        _repository.AddSkill(FirstAidSkill);
    }

    private UpdateCandidateStructuredCollectionsService CreateService() => new(_repository, _logger);

    // ---------- AC1: replace/merge structured collections ----------

    [Fact]
    public async Task UpdateAsync_ReplaceAllCollections_CreatesTheExactSetAndCommitsOnce()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(
                new CandidateOccupationInput(DriverRole, ExperienceMonths: 48, IsCurrent: true, IsPrimary: true))),
            Educations: Patch(Replace(
                new CandidateEducationInput("GRADUATE", "BSC", "Computer Science", "Example Institute", 2019, IsHighest: true))),
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill, "ADVANCED", 48))),
            Languages: Patch(Replace(new CandidateLanguageInput("en", "FLUENT", "FLUENT", "FLUENT")))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var view = Assert.IsType<CandidateStructuredCollectionsView>(result.Profile);
        Assert.Equal(profile.Id, view.ProfileId);

        var occupation = Assert.Single(view.Occupations);
        Assert.Equal(DriverRole, occupation.RoleId);
        Assert.True(occupation.IsPrimary);
        Assert.True(occupation.IsCurrent);
        Assert.Equal(48, occupation.ExperienceMonths);
        Assert.Equal(VerificationStatus.Unverified, occupation.VerificationStatus);

        var education = Assert.Single(view.Educations);
        Assert.Equal("GRADUATE", education.EducationLevelCode);
        Assert.Equal("BSC", education.CourseCode);
        Assert.True(education.IsHighest);

        var skill = Assert.Single(view.Skills);
        Assert.Equal(ForkliftSkill, skill.SkillId);
        Assert.Equal("ADVANCED", skill.Proficiency);

        // Domain normalisation is applied, not bypassed.
        Assert.Equal("EN", Assert.Single(view.Languages).LanguageCode);

        // The whole patch is committed exactly once, and the same facts are persisted.
        Assert.Equal(1, _repository.SaveChangesCount);
        Assert.Single(_repository.OccupationsOf(profile.Id));
        Assert.Single(_repository.EducationsOf(profile.Id));
        Assert.Single(_repository.SkillsOf(profile.Id));
        Assert.Single(_repository.LanguagesOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_MergeUpsertAndRemove_AddsUpdatesAndDeletesWithoutTouchingOtherRecords()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedOccupation(CandidateOccupation.Create(profile.Id, DriverRole, isPrimary: true));
        _repository.SeedSkill(CandidateSkill.Create(profile.Id, ForkliftSkill, "BEGINNER", 6));
        _repository.SeedLanguage(CandidateLanguage.Create(profile.Id, "TA"));

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(new CandidateCollectionPatch<CandidateOccupationInput, CandidateOccupationKey>(
                Upsert: [new CandidateOccupationInput(DriverRole, ExperienceMonths: 60, IsCurrent: true, IsPrimary: true)])),
            Skills: Patch(new CandidateCollectionPatch<CandidateSkillInput, long>(
                Upsert: [new CandidateSkillInput(ForkliftSkill, "ADVANCED", 60), new CandidateSkillInput(FirstAidSkill, "INTERMEDIATE", 12)],
                Remove: [])),
            Languages: Patch(new CandidateCollectionPatch<CandidateLanguageInput, string>(
                Upsert: [new CandidateLanguageInput("EN", "FLUENT")],
                Remove: ["TA"]))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var view = result.Profile!;

        // The existing occupation was merged, not duplicated.
        var occupation = Assert.Single(view.Occupations);
        Assert.Equal(60, occupation.ExperienceMonths);
        Assert.True(occupation.IsCurrent);

        // Upsert updated one skill and created the other.
        Assert.Equal(2, view.Skills.Count);
        Assert.Equal("ADVANCED", view.Skills.Single(s => s.SkillId == ForkliftSkill).Proficiency);
        Assert.Equal(60, view.Skills.Single(s => s.SkillId == ForkliftSkill).ExperienceMonths);
        Assert.Contains(view.Skills, s => s.SkillId == FirstAidSkill);

        // Remove deleted the addressed language; the upserted one remains.
        Assert.Equal("EN", Assert.Single(view.Languages).LanguageCode);
        Assert.DoesNotContain(_repository.LanguagesOf(profile.Id), l => l.LanguageCode == "TA");

        // Education was not mentioned, so it is untouched and still reported.
        Assert.Empty(view.Educations);
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ReplaceRemovesRecordsThatAreNotInTheSuppliedSet()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedSkill(CandidateSkill.Create(profile.Id, ForkliftSkill, "ADVANCED", 48));
        _repository.SeedSkill(CandidateSkill.Create(profile.Id, FirstAidSkill, "INTERMEDIATE", 12));

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill, "ADVANCED", 60)))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        // Replace is the exact set: the omitted skill is gone, not left behind.
        var skill = Assert.Single(result.Profile!.Skills);
        Assert.Equal(ForkliftSkill, skill.SkillId);
        Assert.Equal(60, skill.ExperienceMonths);
        Assert.Single(_repository.SkillsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_ReplaceWithEmptyList_ClearsTheCollection()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedOccupation(CandidateOccupation.Create(profile.Id, DriverRole, isPrimary: true));
        _repository.SeedSkill(CandidateSkill.Create(profile.Id, ForkliftSkill));

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(ClearOccupations()),
            Skills: Patch(ClearSkills())));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Empty(result.Profile!.Occupations);
        Assert.Empty(result.Profile.Skills);
        Assert.Empty(_repository.OccupationsOf(profile.Id));
        Assert.Empty(_repository.SkillsOf(profile.Id));
        Assert.Equal(1, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_ExplicitNullPatch_ClearsTheCollection()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedLanguage(CandidateLanguage.Create(profile.Id, "EN", "FLUENT"));

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Languages: PatchValue<CandidateCollectionPatch<CandidateLanguageInput, string>>.Set(null)));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Empty(result.Profile!.Languages);
        Assert.Empty(_repository.LanguagesOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_UnpatchedCollections_AreReportedUnchanged()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedOccupation(CandidateOccupation.Create(profile.Id, DriverRole, isPrimary: true));
        _repository.SeedEducation(CandidateEducation.Create(profile.Id, "GRADUATE", "BSC"));
        _repository.SeedLanguage(CandidateLanguage.Create(profile.Id, "EN"));

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill)))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var view = result.Profile!;
        Assert.Single(view.Occupations);
        Assert.Single(view.Educations);
        Assert.Single(view.Languages);
        Assert.Single(view.Skills);
    }

    // ---------- AC1: one-primary occupation invariant ----------

    [Fact]
    public async Task UpdateAsync_SingleDeclaredPrimary_DemotesThePreviousPrimaryOccupation()
    {
        var profile = _repository.AddProfile(Caller);
        var previousPrimary = CandidateOccupation.Create(profile.Id, DriverRole, isPrimary: true);
        _repository.SeedOccupation(previousPrimary);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(new CandidateCollectionPatch<CandidateOccupationInput, CandidateOccupationKey>(
                Upsert: [new CandidateOccupationInput(NurseRole, IsPrimary: true)]))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        // Exactly one primary occupation, and the previously primary record was demoted in the same
        // unit of work, so the UX_CandidateOccupations_Profile_Primary index cannot be violated.
        var view = result.Profile!;
        Assert.Equal(2, view.Occupations.Count);
        Assert.Single(view.Occupations, o => o.IsPrimary);
        Assert.Equal(NurseRole, view.Occupations.Single(o => o.IsPrimary).RoleId);
        Assert.Single(_repository.OccupationsOf(profile.Id), o => o.IsPrimary);
    }

    [Fact]
    public async Task UpdateAsync_TwoDeclaredPrimaryOccupations_ReturnsPrimaryOccupationConflictAndMutatesNothing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(
                new CandidateOccupationInput(DriverRole, IsPrimary: true),
                new CandidateOccupationInput(NurseRole, IsPrimary: true)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.PrimaryOccupationConflict, result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.OccupationsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_ReplaceWithoutAPrimaryOccupation_ClearsThePrimaryFlag()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedOccupation(CandidateOccupation.Create(profile.Id, DriverRole, isPrimary: true));

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(new CandidateOccupationInput(DriverRole, ExperienceMonths: 24)))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        // Replace defines the exact set, so a retained record with no declared primary is secondary.
        Assert.False(Assert.Single(result.Profile!.Occupations).IsPrimary);
        Assert.DoesNotContain(_repository.OccupationsOf(profile.Id), o => o.IsPrimary);
    }

    [Fact]
    public async Task UpdateAsync_ReplaceDemotesAnExistingPrimaryThatIsNoLongerDeclaredPrimary()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedOccupation(CandidateOccupation.Create(profile.Id, DriverRole, isPrimary: true));
        _repository.SeedOccupation(CandidateOccupation.Create(profile.Id, NurseRole));

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(
                new CandidateOccupationInput(DriverRole, ExperienceMonths: 36),
                new CandidateOccupationInput(NurseRole, ExperienceMonths: 12, IsPrimary: true)))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var view = result.Profile!;
        Assert.Equal(NurseRole, view.Occupations.Single(o => o.IsPrimary).RoleId);
        Assert.Equal(DriverRole, view.Occupations.Single(o => !o.IsPrimary).RoleId);
        Assert.Single(_repository.OccupationsOf(profile.Id), o => o.IsPrimary);
    }

    [Fact]
    public async Task UpdateAsync_TwoDeclaredHighestEducations_ReturnsHighestEducationConflictAndMutatesNothing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Educations: Patch(Replace(
                new CandidateEducationInput("GRADUATE", IsHighest: true),
                new CandidateEducationInput("POST_GRADUATE", IsHighest: true)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.HighestEducationConflict, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.EducationsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_SingleDeclaredHighestEducation_DemotesThePreviousHighest()
    {
        var profile = _repository.AddProfile(Caller);
        _repository.SeedEducation(CandidateEducation.Create(profile.Id, "GRADUATE", "BSC", isHighest: true));

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Educations: Patch(new CandidateCollectionPatch<CandidateEducationInput, CandidateEducationKey>(
                Upsert: [new CandidateEducationInput("POST_GRADUATE", "MSC", IsHighest: true)]))));

        Assert.True(result.IsSuccess, result.ErrorMessage);

        var view = result.Profile!;
        Assert.Equal(2, view.Educations.Count);
        Assert.Single(view.Educations, e => e.IsHighest);
        Assert.Equal("POST_GRADUATE", view.Educations.Single(e => e.IsHighest).EducationLevelCode);
        Assert.Single(_repository.EducationsOf(profile.Id), e => e.IsHighest);
    }

    // ---------- AC1: duplicate merge keys and idempotency ----------

    [Fact]
    public async Task UpdateAsync_DuplicateOccupationMergeKey_ReturnsValidationFailedInsteadOfSilentlyCollapsing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(
                new CandidateOccupationInput(DriverRole, ExperienceMonths: 12),
                new CandidateOccupationInput(DriverRole, ExperienceMonths: 24)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.OccupationsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_DuplicateSkillAndLanguageKeys_ReturnValidationFailed()
    {
        _repository.AddProfile(Caller);

        var duplicateSkill = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill), new CandidateSkillInput(ForkliftSkill)))));
        var duplicateLanguage = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Languages: Patch(Replace(new CandidateLanguageInput("EN"), new CandidateLanguageInput("en")))));

        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, duplicateSkill.ErrorCode);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, duplicateLanguage.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_RepeatedIdenticalReplace_IsIdempotent()
    {
        var profile = _repository.AddProfile(Caller);

        var request = new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(new CandidateOccupationInput(DriverRole, ExperienceMonths: 48, IsCurrent: true, IsPrimary: true))),
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill, "ADVANCED", 48))));

        var service = CreateService();
        var first = await service.UpdateAsync(request);
        var second = await service.UpdateAsync(request);

        Assert.True(first.IsSuccess, first.ErrorMessage);
        Assert.True(second.IsSuccess, second.ErrorMessage);

        // Re-applying the same patch never duplicates rows the unique indexes guard.
        Assert.Single(second.Profile!.Occupations);
        Assert.Single(second.Profile.Skills);
        Assert.Single(_repository.OccupationsOf(profile.Id));
        Assert.Single(_repository.SkillsOf(profile.Id));
        Assert.Equal(2, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_RemoveOfAnAbsentKey_IsANoOp()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(new CandidateCollectionPatch<CandidateSkillInput, long>(
                Upsert: [],
                Remove: [FirstAidSkill]))));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Empty(result.Profile!.Skills);
        Assert.Empty(_repository.SkillsOf(profile.Id));
    }

    // ---------- AC1: replace/merge cannot be combined ----------

    [Fact]
    public async Task UpdateAsync_ReplaceCombinedWithUpsert_ReturnsValidationFailed()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(new CandidateCollectionPatch<CandidateSkillInput, long>(
                Replace: [new CandidateSkillInput(ForkliftSkill)],
                Upsert: [new CandidateSkillInput(FirstAidSkill)]))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.SkillsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_EmptyMergePatch_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(new CandidateCollectionPatch<CandidateSkillInput, long>())));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_TooManyRecordsInOneCollection_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var tooMany = Enumerable
            .Range(0, UpdateCandidateStructuredCollectionsService.MaxItemsPerCollection + 1)
            .Select(_ => new CandidateLanguageInput("EN"))
            .ToList();

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Languages: Patch(new CandidateCollectionPatch<CandidateLanguageInput, string>(Replace: tooMany))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    // ---------- AC3: stable machine-readable validation and authorization codes ----------

    [Fact]
    public async Task UpdateAsync_EmptyCallerUserAccountId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Guid.Empty,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_EmptyCandidateProfileId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: Guid.Empty,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_NoCollectionPatch_ReturnsValidationFailed()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(
            new UpdateCandidateStructuredCollectionsRequest(CallerUserAccountId: Caller));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_OverlongCorrelationId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill))),
            CorrelationId: new string('c', UpdateCandidateStructuredCollectionsService.MaxCorrelationIdLength + 1)));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_ControlCharacterCorrelationId_ReturnsValidationFailed()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill))),
            CorrelationId: "corr\ninjected"));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_NoProfileForCaller_ReturnsCandidateProfileNotFound()
    {
        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.CandidateProfileNotFound, result.ErrorCode);
        Assert.Null(result.Profile);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_AnotherCandidatesProfileId_ReturnsForbiddenAndMutatesNothing()
    {
        var ownProfile = _repository.AddProfile(Caller);
        var otherProfile = _repository.AddProfile(OtherCaller, OtherProfileId);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: OtherProfileId,
            Occupations: Patch(Replace(new CandidateOccupationInput(DriverRole, IsPrimary: true))),
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.Forbidden, result.ErrorCode);
        Assert.Null(result.Profile);

        // Neither the addressed profile nor the caller's own profile is touched or committed.
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.OccupationsOf(OtherProfileId));
        Assert.Empty(_repository.SkillsOf(OtherProfileId));
        Assert.Empty(_repository.OccupationsOf(ownProfile.Id));
    }

    [Fact]
    public async Task UpdateAsync_ByExplicitProfileId_PatchesOwnProfile()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: profile.Id,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill))),
            CorrelationId: "corr-1"));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(profile.Id, result.Profile!.ProfileId);
    }

    [Fact]
    public async Task UpdateAsync_UnknownRole_ReturnsRoleNotFoundAndMutatesNothing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(new CandidateOccupationInput(999_999)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.RoleNotFound, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.OccupationsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_SpecialisationNotBelongingToTheRole_ReturnsSpecialisationNotFound()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(new CandidateOccupationInput(DriverRole, UnrelatedSpecialisation)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.SpecialisationNotFound, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.OccupationsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_SpecialisationBelongingToTheRole_IsAccepted()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(new CandidateOccupationInput(DriverRole, DriverSpecialisation)))));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(DriverSpecialisation, Assert.Single(result.Profile!.Occupations).SpecialisationId);
    }

    [Fact]
    public async Task UpdateAsync_UnknownSkill_ReturnsSkillNotFoundAndMutatesNothing()
    {
        var profile = _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(999_999)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.SkillNotFound, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
        Assert.Empty(_repository.SkillsOf(profile.Id));
    }

    [Fact]
    public async Task UpdateAsync_NonPositiveTaxonomyIds_ReturnValidationFailed()
    {
        _repository.AddProfile(Caller);

        var zeroRole = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(new CandidateOccupationInput(0)))));
        var zeroSkill = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(0)))));

        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, zeroRole.ErrorCode);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, zeroSkill.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-48)]
    public async Task UpdateAsync_NegativeExperienceMonths_ReturnsValidationFailedInsteadOfThrowing(int experienceMonths)
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(new CandidateOccupationInput(DriverRole, ExperienceMonths: experienceMonths)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_BlankEducationLevelCode_ReturnsValidationFailedInsteadOfThrowing()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Educations: Patch(Replace(new CandidateEducationInput("   ")))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_CompletionYearOutOfRange_ReturnsValidationFailedInsteadOfThrowing()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Educations: Patch(Replace(new CandidateEducationInput("GRADUATE", CompletionYear: 1800)))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_OverlongLanguageCode_ReturnsValidationFailedInsteadOfThrowing()
    {
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Languages: Patch(Replace(new CandidateLanguageInput(new string('X', 40))))));

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(0, _repository.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateAsync_FailedRequestAfterAValidOne_LeavesTheCommittedStateIntact()
    {
        var profile = _repository.AddProfile(Caller);
        var service = CreateService();

        var committed = await service.UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill, "ADVANCED", 48)))));

        var rejected = await service.UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(999_999)))));

        Assert.True(committed.IsSuccess, committed.ErrorMessage);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.SkillNotFound, rejected.ErrorCode);

        // A rejected request never mutates or commits, so the earlier state is unchanged.
        Assert.Equal(1, _repository.SaveChangesCount);
        var skill = Assert.Single(_repository.SkillsOf(profile.Id));
        Assert.Equal(ForkliftSkill, skill.SkillId);
        Assert.Equal("ADVANCED", skill.Proficiency);
    }

    // ---------- AC2: no parallel domain concept, table or API operation ----------

    [Fact]
    public void UpdateSlice_ReusesCanonicalDomainEntitiesAndPublishedReadViews()
    {
        // The write aggregate exposes the canonical IW8-116/117 domain entities, not replacements.
        Assert.Equal(
            typeof(CandidateProfile),
            typeof(CandidateStructuredCollectionsAggregate)
                .GetProperty(nameof(CandidateStructuredCollectionsAggregate.Profile))!.PropertyType);
        Assert.Equal(
            typeof(CandidateOccupation),
            typeof(CandidateStructuredCollectionsAggregate)
                .GetProperty(nameof(CandidateStructuredCollectionsAggregate.Occupations))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateEducation),
            typeof(CandidateStructuredCollectionsAggregate)
                .GetProperty(nameof(CandidateStructuredCollectionsAggregate.Educations))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateSkill),
            typeof(CandidateStructuredCollectionsAggregate)
                .GetProperty(nameof(CandidateStructuredCollectionsAggregate.Skills))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateLanguage),
            typeof(CandidateStructuredCollectionsAggregate)
                .GetProperty(nameof(CandidateStructuredCollectionsAggregate.Languages))!
                .PropertyType.GetGenericArguments()[0]);

        // The response reuses the read views already published by IW8-122, so the write and read
        // stories cannot drift into two representations of the same facts.
        Assert.Equal(
            typeof(CandidateOccupationView),
            typeof(CandidateStructuredCollectionsView)
                .GetProperty(nameof(CandidateStructuredCollectionsView.Occupations))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateEducationView),
            typeof(CandidateStructuredCollectionsView)
                .GetProperty(nameof(CandidateStructuredCollectionsView.Educations))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateSkillView),
            typeof(CandidateStructuredCollectionsView)
                .GetProperty(nameof(CandidateStructuredCollectionsView.Skills))!
                .PropertyType.GetGenericArguments()[0]);
        Assert.Equal(
            typeof(CandidateLanguageView),
            typeof(CandidateStructuredCollectionsView)
                .GetProperty(nameof(CandidateStructuredCollectionsView.Languages))!
                .PropertyType.GetGenericArguments()[0]);

        // The verification lifecycle is reported as the canonical E02 enum and is never settable
        // through this slice's inputs.
        Assert.Equal(
            typeof(VerificationStatus),
            typeof(CandidateOccupationView).GetProperty(nameof(CandidateOccupationView.VerificationStatus))!.PropertyType);
        foreach (var inputType in new[]
                 {
                     typeof(CandidateOccupationInput), typeof(CandidateEducationInput),
                     typeof(CandidateSkillInput), typeof(CandidateLanguageInput)
                 })
        {
            Assert.DoesNotContain(
                inputType.GetProperties(),
                property => property.Name.Contains("Verification", StringComparison.OrdinalIgnoreCase));
        }

        // No type in the slice can become a parallel mutable domain concept or a second EF entity.
        var sliceTypes = typeof(UpdateCandidateStructuredCollectionsService).Assembly
            .GetTypes()
            .Where(type => type.Namespace == typeof(UpdateCandidateStructuredCollectionsService).Namespace)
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
        var portMethods = typeof(ICandidateStructuredCollectionsWriteRepository)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(method => method.Name)
            .Order()
            .ToList();

        // The write surface is exactly the occupations/education/skills/languages slice: no
        // preference, credential, asset, consent, discoverability or commercial mutation is
        // reachable from here.
        Assert.Equal(
            [
                "AddEducationAsync",
                "AddLanguageAsync",
                "AddOccupationAsync",
                "AddSkillAsync",
                "GetByIdAsync",
                "GetByUserAccountIdAsync",
                "RemoveEducationAsync",
                "RemoveLanguageAsync",
                "RemoveOccupationAsync",
                "RemoveSkillAsync",
                "RoleExistsAsync",
                "SaveChangesAsync",
                "SkillExistsAsync",
                "SpecialisationBelongsToRoleAsync"
            ],
            portMethods);

        foreach (var forbidden in new[]
                 {
                     "Credential", "Asset", "Consent", "Discoverability", "WorkPreference",
                     "LocationPreference", "Unlock", "Payment", "Subscription", "Entitlement"
                 })
        {
            Assert.DoesNotContain(
                portMethods,
                name => name.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
        }

        // The request contract exposes no credential/asset/consent/commercial field either.
        var requestProperties = typeof(UpdateCandidateStructuredCollectionsRequest)
            .GetProperties()
            .Select(property => property.Name)
            .ToList();

        foreach (var forbidden in new[]
                 {
                     "Credential", "Asset", "Consent", "Discoverability", "Unlock", "Payment",
                     "Subscription", "Entitlement", "OrganisationId", "WorkPreference"
                 })
        {
            Assert.DoesNotContain(
                requestProperties,
                name => name.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
        }

        // Nothing in the slice can set the canonical privacy flag on the profile: discoverability
        // stays owned by the candidate privacy story.
        Assert.DoesNotContain(
            portMethods,
            name => name.Contains("SetDiscoverability", StringComparison.OrdinalIgnoreCase));
    }

    // ---------- AC5: no sensitive value in the returned view or in logs ----------

    [Fact]
    public async Task UpdateAsync_Success_LogsNoCandidateSuppliedTextIdentityOrCredentialValues()
    {
        const string institution = "Asha Sensitive Institute";
        _repository.AddProfile(Caller);

        var result = await CreateService().UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Occupations: Patch(Replace(new CandidateOccupationInput(DriverRole, ExperienceMonths: 48, IsCurrent: true, IsPrimary: true))),
            Educations: Patch(Replace(new CandidateEducationInput("GRADUATE", "BSC", "Computer Science", institution, 2019))),
            Skills: Patch(Replace(new CandidateSkillInput(ForkliftSkill, "ADVANCED", 48))),
            Languages: Patch(Replace(new CandidateLanguageInput("EN", "FLUENT"))),
            CorrelationId: "corr-safe"));

        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.Equal(institution, Assert.Single(result.Profile!.Educations).Institution);

        var log = string.Join("\n", _logger.Messages);

        Assert.False(string.IsNullOrWhiteSpace(log));
        Assert.DoesNotContain(institution, log, StringComparison.Ordinal);
        Assert.DoesNotContain(Caller.ToString(), log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(OtherCaller.ToString(), log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@", log, StringComparison.Ordinal);
        foreach (var fragment in new[] { "otp", "token", "aadhaar", "pan", "password", "credentialnumber" })
        {
            Assert.DoesNotContain(fragment, log, StringComparison.OrdinalIgnoreCase);
        }

        // The outcome, the patched collections and the elapsed time stay observable so a failed
        // patch remains diagnosable without exposing candidate data.
        Assert.Contains("UpdateCandidateStructuredCollections succeeded", log, StringComparison.Ordinal);
        Assert.Contains("elapsed", log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Occupations", log, StringComparison.Ordinal);
        Assert.Contains("corr-safe", log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UpdateAsync_DeniedAndRejectedRequests_LogStableOutcomeAndNoProfileData()
    {
        const string institution = "Asha Sensitive Institute";
        _repository.AddProfile(Caller);
        _repository.AddProfile(OtherCaller, OtherProfileId);

        var service = CreateService();

        var forbidden = await service.UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            CandidateProfileId: OtherProfileId,
            Educations: Patch(Replace(new CandidateEducationInput("GRADUATE", "BSC", "Computer Science", institution, 2019)))));

        var rejected = await service.UpdateAsync(new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: Caller,
            Skills: Patch(Replace(new CandidateSkillInput(999_999)))));

        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.Forbidden, forbidden.ErrorCode);
        Assert.Equal(UpdateCandidateStructuredCollectionsErrorCodes.SkillNotFound, rejected.ErrorCode);

        var log = string.Join("\n", _logger.Messages);

        Assert.Contains("denied", log, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rejected", log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(institution, log, StringComparison.Ordinal);
        Assert.DoesNotContain("@", log, StringComparison.Ordinal);
        Assert.DoesNotContain(Caller.ToString(), log, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- Test data helpers ----------

    private static PatchValue<CandidateCollectionPatch<TItem, TKey>> Patch<TItem, TKey>(
        CandidateCollectionPatch<TItem, TKey> patch)
        where TItem : class =>
        PatchValue<CandidateCollectionPatch<TItem, TKey>>.Set(patch);

    // Typed Replace overloads: a whole-collection replacement must be unambiguous about which
    // collection (and therefore which merge key type) it targets.
    private static CandidateCollectionPatch<CandidateOccupationInput, CandidateOccupationKey>
        Replace(params CandidateOccupationInput[] items) =>
        new(Replace: items);

    private static CandidateCollectionPatch<CandidateEducationInput, CandidateEducationKey>
        Replace(params CandidateEducationInput[] items) =>
        new(Replace: items);

    private static CandidateCollectionPatch<CandidateSkillInput, long>
        Replace(params CandidateSkillInput[] items) =>
        new(Replace: items);

    private static CandidateCollectionPatch<CandidateLanguageInput, string>
        Replace(params CandidateLanguageInput[] items) =>
        new(Replace: items);

    /// <summary>An explicit "replace with the empty set", which clears the collection.</summary>
    private static CandidateCollectionPatch<CandidateOccupationInput, CandidateOccupationKey>
        ClearOccupations() => new(Replace: []);

    /// <summary>An explicit "replace with the empty set", which clears the collection.</summary>
    private static CandidateCollectionPatch<CandidateSkillInput, long> ClearSkills() => new(Replace: []);

    // ---------- Test doubles ----------

    private sealed class InMemoryCandidateStructuredCollectionsWriteRepository
        : ICandidateStructuredCollectionsWriteRepository
    {
        private readonly Dictionary<Guid, CandidateProfile> _profiles = [];
        private readonly Dictionary<Guid, List<CandidateOccupation>> _occupations = [];
        private readonly Dictionary<Guid, List<CandidateEducation>> _educations = [];
        private readonly Dictionary<Guid, List<CandidateSkill>> _skills = [];
        private readonly Dictionary<Guid, List<CandidateLanguage>> _languages = [];
        private readonly HashSet<long> _roles = [];
        private readonly Dictionary<long, long> _specialisations = [];
        private readonly HashSet<long> _skills2 = [];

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
            _occupations[profile.Id] = [];
            _educations[profile.Id] = [];
            _skills[profile.Id] = [];
            _languages[profile.Id] = [];

            return profile;
        }

        public void AddRole(long roleId) => _roles.Add(roleId);

        public void AddSpecialisation(long specialisationId, long roleId) =>
            _specialisations[specialisationId] = roleId;

        public void AddSkill(long skillId) => _skills2.Add(skillId);

        public void SeedOccupation(CandidateOccupation occupation) =>
            _occupations[occupation.CandidateProfileId].Add(occupation);

        public void SeedEducation(CandidateEducation education) =>
            _educations[education.CandidateProfileId].Add(education);

        public void SeedSkill(CandidateSkill skill) => _skills[skill.CandidateProfileId].Add(skill);

        public void SeedLanguage(CandidateLanguage language) =>
            _languages[language.CandidateProfileId].Add(language);

        public IReadOnlyList<CandidateOccupation> OccupationsOf(Guid profileId) => _occupations[profileId];

        public IReadOnlyList<CandidateEducation> EducationsOf(Guid profileId) => _educations[profileId];

        public IReadOnlyList<CandidateSkill> SkillsOf(Guid profileId) => _skills[profileId];

        public IReadOnlyList<CandidateLanguage> LanguagesOf(Guid profileId) => _languages[profileId];

        public Task<CandidateStructuredCollectionsAggregate?> GetByUserAccountIdAsync(
            Guid userAccountId,
            CancellationToken cancellationToken = default)
        {
            var profile = _profiles.Values.FirstOrDefault(p => p.UserAccountId == userAccountId);
            return Task.FromResult(profile is null ? null : Aggregate(profile));
        }

        public Task<CandidateStructuredCollectionsAggregate?> GetByIdAsync(
            Guid candidateProfileId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                _profiles.TryGetValue(candidateProfileId, out var profile) ? Aggregate(profile) : null);

        public Task<bool> RoleExistsAsync(long roleId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_roles.Contains(roleId));

        public Task<bool> SpecialisationBelongsToRoleAsync(
            long specialisationId,
            long roleId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                _specialisations.TryGetValue(specialisationId, out var owner) && owner == roleId);

        public Task<bool> SkillExistsAsync(long skillId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_skills2.Contains(skillId));

        public Task AddOccupationAsync(
            CandidateOccupation occupation,
            CancellationToken cancellationToken = default)
        {
            _occupations[occupation.CandidateProfileId].Add(occupation);
            return Task.CompletedTask;
        }

        public Task RemoveOccupationAsync(
            CandidateOccupation occupation,
            CancellationToken cancellationToken = default)
        {
            _occupations[occupation.CandidateProfileId].Remove(occupation);
            return Task.CompletedTask;
        }

        public Task AddEducationAsync(
            CandidateEducation education,
            CancellationToken cancellationToken = default)
        {
            _educations[education.CandidateProfileId].Add(education);
            return Task.CompletedTask;
        }

        public Task RemoveEducationAsync(
            CandidateEducation education,
            CancellationToken cancellationToken = default)
        {
            _educations[education.CandidateProfileId].Remove(education);
            return Task.CompletedTask;
        }

        public Task AddSkillAsync(CandidateSkill skill, CancellationToken cancellationToken = default)
        {
            _skills[skill.CandidateProfileId].Add(skill);
            return Task.CompletedTask;
        }

        public Task RemoveSkillAsync(CandidateSkill skill, CancellationToken cancellationToken = default)
        {
            _skills[skill.CandidateProfileId].Remove(skill);
            return Task.CompletedTask;
        }

        public Task AddLanguageAsync(
            CandidateLanguage language,
            CancellationToken cancellationToken = default)
        {
            _languages[language.CandidateProfileId].Add(language);
            return Task.CompletedTask;
        }

        public Task RemoveLanguageAsync(
            CandidateLanguage language,
            CancellationToken cancellationToken = default)
        {
            _languages[language.CandidateProfileId].Remove(language);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCount++;
            return Task.CompletedTask;
        }

        private CandidateStructuredCollectionsAggregate Aggregate(CandidateProfile profile) =>
            new(
                profile,
                [.. _occupations[profile.Id]],
                [.. _educations[profile.Id]],
                [.. _skills[profile.Id]],
                [.. _languages[profile.Id]]);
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
