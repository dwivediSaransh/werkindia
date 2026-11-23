using System.Diagnostics;
using IndiaWorks.Domain.E06;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Replaces or merges the structured collections of the authenticated candidate's own progressive
/// profile: occupations, education, skills and languages.
///
/// Editing model. Each collection is patched in one of two ways, and they are mutually exclusive so
/// the resulting set is never ambiguous:
/// <list type="bullet">
/// <item><description>
/// <b>Replace</b> - the supplied records are the exact set. Records are matched on the collection's
/// merge key, the supplied values are applied, and any existing record whose key is not present is
/// removed. An empty list (or <c>Set(null)</c>) therefore clears the collection, and a replace that
/// declares no primary/highest record clears that flag.
/// </description></item>
/// <item><description>
/// <b>Merge</b> - <c>Upsert</c> creates or overwrites the record at that merge key and
/// <c>Remove</c> deletes the addressed keys. Removing a key that is not present is a no-op, so a
/// retried request is idempotent.
/// </description></item>
/// </list>
///
/// Merge keys are the model's own uniqueness keys, so no parallel identity concept is introduced:
/// occupation = (role, specialisation), education = (level code, course code), skill = taxonomy
/// skill id, language = language code. A duplicate key inside one request is rejected rather than
/// silently collapsed.
///
/// Invariants. At most one occupation may be primary and at most one education record may be
/// highest. A request that declares more than one is rejected with a stable conflict code, and a
/// single declared primary/highest demotes every other record through the domain's own
/// <see cref="CandidateOccupation.MakePrimary"/> / <see cref="CandidateEducation.MakeHighest"/>
/// behaviour, so the invariant holds inside the unit of work before the IW8-121 filtered unique
/// indexes are consulted. Verification status is never settable here: it belongs to the
/// verification workflow.
///
/// Ordering is fixed and fail-closed: validate the request shape, load only the caller's own
/// profile, prove ownership, build and validate the complete patch plan (taxonomy references,
/// duplicate keys and both invariants), then mutate and commit once. A rejected request never
/// mutates state and never returns profile data.
///
/// Candidate privacy is untouched by this slice: consent and discoverability are not reachable from
/// here, and no commercial, subscription or entitlement state is consulted or can override them.
/// Logs carry a masked caller reference, the profile id, the patched collection names, the outcome
/// and the elapsed time - never a display name, contact value, credential value, token or any
/// candidate-supplied free text.
/// </summary>
public sealed class UpdateCandidateStructuredCollectionsService(
    ICandidateStructuredCollectionsWriteRepository repository,
    ILogger<UpdateCandidateStructuredCollectionsService> logger)
{
    /// <summary>Upper bound for an accepted correlation id, so log input stays bounded.</summary>
    public const int MaxCorrelationIdLength = 100;

    /// <summary>
    /// Upper bound for the number of records one collection patch may carry, so a single request
    /// cannot turn into unbounded validation or write work.
    /// </summary>
    public const int MaxItemsPerCollection = 200;

    public async Task<UpdateCandidateStructuredCollectionsResult> UpdateAsync(
        UpdateCandidateStructuredCollectionsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var startedAt = Stopwatch.GetTimestamp();

        // 1. Validate the request shape before touching persistence.
        if (request.CallerUserAccountId == Guid.Empty)
        {
            return Reject("CallerUserAccountId must not be empty.", null);
        }

        if (request.CandidateProfileId.HasValue && request.CandidateProfileId.Value == Guid.Empty)
        {
            return Reject("CandidateProfileId must not be empty when supplied.", request.CorrelationId);
        }

        if (!IsAcceptableCorrelationId(request.CorrelationId))
        {
            return Reject(
                $"CorrelationId must be at most {MaxCorrelationIdLength} characters and contain no control characters.",
                null);
        }

        if (!HasAnyPatch(request))
        {
            return Reject("At least one structured collection must be supplied to patch.", request.CorrelationId);
        }

        var shapeError =
            ValidatePatchShape(request.Occupations, "Occupations") ??
            ValidatePatchShape(request.Educations, "Educations") ??
            ValidatePatchShape(request.Skills, "Skills") ??
            ValidatePatchShape(request.Languages, "Languages");

        if (shapeError is not null)
        {
            return Reject(shapeError, request.CorrelationId);
        }

        // 2. Load only the records this use case needs: the caller's own profile aggregate.
        var aggregate = request.CandidateProfileId.HasValue
            ? await repository.GetByIdAsync(request.CandidateProfileId.Value, cancellationToken)
            : await repository.GetByUserAccountIdAsync(request.CallerUserAccountId, cancellationToken);

        if (aggregate is null)
        {
            logger.LogWarning(
                "UpdateCandidateStructuredCollections: no candidate profile found for caller {CallerRef} correlation {CorrelationId}",
                MaskGuid(request.CallerUserAccountId),
                request.CorrelationId ?? "-");

            return UpdateCandidateStructuredCollectionsResult.Fail(
                UpdateCandidateStructuredCollectionsErrorCodes.CandidateProfileNotFound,
                "No candidate profile exists for the authenticated account.");
        }

        // 3. Authorize ownership before any business mutation.
        if (aggregate.Profile.UserAccountId != request.CallerUserAccountId)
        {
            logger.LogWarning(
                "UpdateCandidateStructuredCollections: caller {CallerRef} denied patch of profile {ProfileId} correlation {CorrelationId}",
                MaskGuid(request.CallerUserAccountId),
                aggregate.Profile.Id,
                request.CorrelationId ?? "-");

            return UpdateCandidateStructuredCollectionsResult.Fail(
                UpdateCandidateStructuredCollectionsErrorCodes.Forbidden,
                "The candidate profile is not owned by the authenticated account.");
        }

        // 4. Build the complete, fully validated plan before a single record is mutated, so a
        //    rejected request cannot leave a half-applied edit. Domain models validate and normalise
        //    the supplied values, so their ArgumentException/ArgumentOutOfRangeException is
        //    translated to VALIDATION_FAILED - a rejected value is a stable product result rather
        //    than an unhandled failure.
        PlanResult<CollectionsPlan> planned;

        try
        {
            planned = await TryBuildPlanAsync(aggregate, request, cancellationToken);
        }
        catch (Exception exception) when (exception is ArgumentException or ArgumentOutOfRangeException)
        {
            logger.LogWarning(
                "UpdateCandidateStructuredCollections rejected for profile {ProfileId}: {Reason} correlation {CorrelationId}",
                aggregate.Profile.Id,
                exception.Message,
                request.CorrelationId ?? "-");

            return UpdateCandidateStructuredCollectionsResult.Fail(
                UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed,
                exception.Message);
        }

        if (!planned.IsSuccess)
        {
            logger.LogWarning(
                "UpdateCandidateStructuredCollections rejected for profile {ProfileId} code {ErrorCode} correlation {CorrelationId}",
                aggregate.Profile.Id,
                planned.ErrorCode,
                request.CorrelationId ?? "-");

            return UpdateCandidateStructuredCollectionsResult.Fail(planned.ErrorCode!, planned.ErrorMessage!);
        }

        var plan = planned.Value!;

        // 5. Apply the plan and commit every staged change in one transaction.
        var appliedCollections = new List<string>(4);

        await ApplyAsync(plan, appliedCollections, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        var view = ToView(aggregate.Profile.Id, plan);

        logger.LogInformation(
            "UpdateCandidateStructuredCollections succeeded for profile {ProfileId} collections {Collections} elapsed {ElapsedMs}ms correlation {CorrelationId}",
            aggregate.Profile.Id,
            string.Join(',', appliedCollections),
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
            request.CorrelationId ?? "-");

        return UpdateCandidateStructuredCollectionsResult.Ok(view);
    }

    // ---------- Shape validation ----------

    private static bool HasAnyPatch(UpdateCandidateStructuredCollectionsRequest request) =>
        request.Occupations.IsSpecified ||
        request.Educations.IsSpecified ||
        request.Skills.IsSpecified ||
        request.Languages.IsSpecified;

    private static string? ValidatePatchShape<TItem, TKey>(
        PatchValue<CandidateCollectionPatch<TItem, TKey>> patch,
        string collectionName)
        where TItem : class
    {
        if (!patch.IsSpecified)
        {
            return null;
        }

        // A null patch is a deliberate clear and needs no further shape checks.
        var value = patch.Value;
        if (value is null)
        {
            return null;
        }

        if (value.Replace is not null && (value.Upsert is not null || value.Remove is not null))
        {
            return $"{collectionName}: Replace cannot be combined with Upsert or Remove because it already defines the exact set.";
        }

        if (value.Replace is null && IsEmpty(value.Upsert) && IsEmpty(value.Remove))
        {
            return $"{collectionName}: a merge patch must supply at least one record to upsert or one key to remove.";
        }

        var count = (value.Replace?.Count ?? 0) + (value.Upsert?.Count ?? 0) + (value.Remove?.Count ?? 0);

        if (count > MaxItemsPerCollection)
        {
            return $"{collectionName}: at most {MaxItemsPerCollection} records may be patched in one request.";
        }

        return null;
    }

    private static bool IsEmpty<T>(IReadOnlyList<T>? values) => values is null || values.Count == 0;

    // ---------- Planning ----------

    private async Task<PlanResult<CollectionsPlan>> TryBuildPlanAsync(
        CandidateStructuredCollectionsAggregate aggregate,
        UpdateCandidateStructuredCollectionsRequest request,
        CancellationToken cancellationToken)
    {
        var occupations = await PlanOccupationsAsync(aggregate, request, cancellationToken);
        if (!occupations.IsSuccess)
        {
            return PlanResult<CollectionsPlan>.Fail(occupations.ErrorCode!, occupations.ErrorMessage!);
        }

        var educations = PlanEducations(aggregate, request);
        if (!educations.IsSuccess)
        {
            return PlanResult<CollectionsPlan>.Fail(educations.ErrorCode!, educations.ErrorMessage!);
        }

        var skills = await PlanSkillsAsync(aggregate, request, cancellationToken);
        if (!skills.IsSuccess)
        {
            return PlanResult<CollectionsPlan>.Fail(skills.ErrorCode!, skills.ErrorMessage!);
        }

        var languages = PlanLanguages(aggregate, request);
        if (!languages.IsSuccess)
        {
            return PlanResult<CollectionsPlan>.Fail(languages.ErrorCode!, languages.ErrorMessage!);
        }

        return PlanResult<CollectionsPlan>.Ok(new CollectionsPlan(
            Occupations: occupations.Value!,
            Educations: educations.Value!,
            Skills: skills.Value!,
            Languages: languages.Value!));
    }

    private async Task<PlanResult<PlannedCollection<OccupationEntry, CandidateOccupation>>> PlanOccupationsAsync(
        CandidateStructuredCollectionsAggregate aggregate,
        UpdateCandidateStructuredCollectionsRequest request,
        CancellationToken cancellationToken)
    {
        if (!request.Occupations.IsSpecified)
        {
            return Unchanged(aggregate.Occupations, occupation => new OccupationEntry(occupation, IsNew: false, Input: null));
        }

        var profileId = aggregate.Profile.Id;
        var patch = request.Occupations.Value;
        var supplied = patch?.Replace ?? patch?.Upsert ?? [];
        var replaceMode = patch is null || patch.Replace is not null;

        var seenKeys = new HashSet<(long RoleId, long? SpecialisationId)>();
        var declaredPrimaryCount = 0;

        foreach (var input in supplied)
        {
            if (input.RoleId <= 0)
            {
                return ValidationFailure<PlannedCollection<OccupationEntry, CandidateOccupation>>(
                    "Occupations: RoleId must be a positive taxonomy role id.");
            }

            if (input.ExperienceMonths < 0)
            {
                return ValidationFailure<PlannedCollection<OccupationEntry, CandidateOccupation>>(
                    "Occupations: ExperienceMonths must not be negative.");
            }

            if (!seenKeys.Add((input.RoleId, input.SpecialisationId)))
            {
                return ValidationFailure<PlannedCollection<OccupationEntry, CandidateOccupation>>(
                    "Occupations: the same role and specialisation may only appear once per request.");
            }

            if (input.IsPrimary)
            {
                declaredPrimaryCount++;
            }
        }

        if (declaredPrimaryCount > 1)
        {
            return PlanResult<PlannedCollection<OccupationEntry, CandidateOccupation>>.Fail(
                UpdateCandidateStructuredCollectionsErrorCodes.PrimaryOccupationConflict,
                "At most one occupation may be marked primary.");
        }

        // Taxonomy references are proven to exist before anything is staged, so an unknown
        // reference is a stable validation result instead of a foreign key failure.
        foreach (var roleId in supplied.Select(item => item.RoleId).Distinct())
        {
            if (!await repository.RoleExistsAsync(roleId, cancellationToken))
            {
                return PlanResult<PlannedCollection<OccupationEntry, CandidateOccupation>>.Fail(
                    UpdateCandidateStructuredCollectionsErrorCodes.RoleNotFound,
                    "An occupation references a taxonomy role that does not exist.");
            }
        }

        foreach (var item in supplied.Where(item => item.SpecialisationId.HasValue))
        {
            if (!await repository.SpecialisationBelongsToRoleAsync(
                    item.SpecialisationId!.Value,
                    item.RoleId,
                    cancellationToken))
            {
                return PlanResult<PlannedCollection<OccupationEntry, CandidateOccupation>>.Fail(
                    UpdateCandidateStructuredCollectionsErrorCodes.SpecialisationNotFound,
                    "An occupation references a specialisation that does not exist for that role.");
            }
        }

        var entries = new List<OccupationEntry>(supplied.Count);

        foreach (var input in supplied)
        {
            var existing = aggregate.Occupations.FirstOrDefault(occupation =>
                occupation.RoleId == input.RoleId &&
                occupation.SpecialisationId == input.SpecialisationId);

            entries.Add(existing is not null
                ? new OccupationEntry(existing, IsNew: false, input)
                : new OccupationEntry(
                    CandidateOccupation.Create(
                        profileId,
                        input.RoleId,
                        input.SpecialisationId,
                        input.ExperienceMonths,
                        input.IsPrimary,
                        input.IsCurrent),
                    IsNew: true,
                    input));
        }

        var targetKeys = entries
            .Select(entry => (entry.Entity.RoleId, entry.Entity.SpecialisationId))
            .ToHashSet();
        var removeKeys = new HashSet<(long RoleId, long? SpecialisationId)>();

        if (replaceMode)
        {
            removeKeys = aggregate.Occupations
                .Select(occupation => (occupation.RoleId, occupation.SpecialisationId))
                .Where(key => !targetKeys.Contains(key))
                .ToHashSet();
        }
        else
        {
            foreach (var key in patch!.Remove ?? [])
            {
                if (key.RoleId <= 0)
                {
                    return ValidationFailure<PlannedCollection<OccupationEntry, CandidateOccupation>>(
                        "Occupations: a removal key must be a positive taxonomy role id.");
                }

                removeKeys.Add((key.RoleId, key.SpecialisationId));
            }
        }

        var removed = aggregate.Occupations
            .Where(occupation => removeKeys.Contains((occupation.RoleId, occupation.SpecialisationId)))
            .ToList();

        // A merge keeps every record the request did not address; a replace has already defined the
        // exact set through its supplied records.
        if (!replaceMode)
        {
            foreach (var kept in aggregate.Occupations.Where(occupation => !removed.Contains(occupation)))
            {
                if (!entries.Any(entry => ReferenceEquals(entry.Entity, kept)))
                {
                    entries.Add(new OccupationEntry(kept, IsNew: false, Input: null));
                }
            }
        }

        return PlanResult<PlannedCollection<OccupationEntry, CandidateOccupation>>.Ok(
            new PlannedCollection<OccupationEntry, CandidateOccupation>(entries, removed, IsPatched: true, IsReplaceMode: replaceMode));
    }

    private PlanResult<PlannedCollection<EducationEntry, CandidateEducation>> PlanEducations(
        CandidateStructuredCollectionsAggregate aggregate,
        UpdateCandidateStructuredCollectionsRequest request)
    {
        if (!request.Educations.IsSpecified)
        {
            return Unchanged(aggregate.Educations, education => new EducationEntry(education, IsNew: false, Input: null));
        }

        var profileId = aggregate.Profile.Id;
        var patch = request.Educations.Value;
        var supplied = patch?.Replace ?? patch?.Upsert ?? [];
        var replaceMode = patch is null || patch.Replace is not null;

        var seenKeys = new HashSet<(string LevelCode, string? CourseCode)>();
        var declaredHighestCount = 0;
        var entries = new List<EducationEntry>(supplied.Count);

        foreach (var input in supplied)
        {
            // The probe validates and normalises the level/course codes through the domain model, so
            // the merge key is exactly the value the entity persists and the field rules are not
            // duplicated in the application layer.
            var probe = CandidateEducation.Create(
                profileId,
                input.EducationLevelCode,
                input.CourseCode,
                input.FieldOfStudy,
                input.Institution,
                input.CompletionYear,
                input.IsHighest);

            if (!seenKeys.Add((probe.EducationLevelCode, probe.CourseCode)))
            {
                return ValidationFailure<PlannedCollection<EducationEntry, CandidateEducation>>(
                    "Educations: the same level code and course code may only appear once per request.");
            }

            if (input.IsHighest)
            {
                declaredHighestCount++;
            }

            var existing = aggregate.Educations.FirstOrDefault(education =>
                education.EducationLevelCode == probe.EducationLevelCode &&
                education.CourseCode == probe.CourseCode);

            entries.Add(existing is not null
                ? new EducationEntry(existing, IsNew: false, input)
                : new EducationEntry(probe, IsNew: true, input));
        }

        if (declaredHighestCount > 1)
        {
            return PlanResult<PlannedCollection<EducationEntry, CandidateEducation>>.Fail(
                UpdateCandidateStructuredCollectionsErrorCodes.HighestEducationConflict,
                "At most one education record may be marked highest.");
        }

        var targetKeys = entries
            .Select(entry => (entry.Entity.EducationLevelCode, entry.Entity.CourseCode))
            .ToHashSet();
        var removeKeys = new HashSet<(string LevelCode, string? CourseCode)>();

        if (replaceMode)
        {
            removeKeys = aggregate.Educations
                .Select(education => (education.EducationLevelCode, education.CourseCode))
                .Where(key => !targetKeys.Contains(key))
                .ToHashSet();
        }
        else
        {
            foreach (var key in patch!.Remove ?? [])
            {
                var probe = CandidateEducation.Create(profileId, key.EducationLevelCode, key.CourseCode);
                removeKeys.Add((probe.EducationLevelCode, probe.CourseCode));
            }
        }

        var removed = aggregate.Educations
            .Where(education => removeKeys.Contains((education.EducationLevelCode, education.CourseCode)))
            .ToList();

        // A merge keeps every record the request did not address; a replace has already defined the
        // exact set through its supplied records.
        if (!replaceMode)
        {
            foreach (var kept in aggregate.Educations.Where(education => !removed.Contains(education)))
            {
                if (!entries.Any(entry => ReferenceEquals(entry.Entity, kept)))
                {
                    entries.Add(new EducationEntry(kept, IsNew: false, Input: null));
                }
            }
        }

        return PlanResult<PlannedCollection<EducationEntry, CandidateEducation>>.Ok(
            new PlannedCollection<EducationEntry, CandidateEducation>(entries, removed, IsPatched: true, IsReplaceMode: replaceMode));
    }

    private async Task<PlanResult<PlannedCollection<SkillEntry, CandidateSkill>>> PlanSkillsAsync(
        CandidateStructuredCollectionsAggregate aggregate,
        UpdateCandidateStructuredCollectionsRequest request,
        CancellationToken cancellationToken)
    {
        if (!request.Skills.IsSpecified)
        {
            return Unchanged(aggregate.Skills, skill => new SkillEntry(skill, IsNew: false, Input: null));
        }

        var profileId = aggregate.Profile.Id;
        var patch = request.Skills.Value;
        var supplied = patch?.Replace ?? patch?.Upsert ?? [];
        var replaceMode = patch is null || patch.Replace is not null;

        var seenKeys = new HashSet<long>();

        foreach (var input in supplied)
        {
            if (input.SkillId <= 0)
            {
                return ValidationFailure<PlannedCollection<SkillEntry, CandidateSkill>>(
                    "Skills: SkillId must be a positive taxonomy skill id.");
            }

            if (!seenKeys.Add(input.SkillId))
            {
                return ValidationFailure<PlannedCollection<SkillEntry, CandidateSkill>>(
                    "Skills: the same taxonomy skill may only appear once per request.");
            }
        }

        foreach (var skillId in supplied.Select(item => item.SkillId).Distinct())
        {
            if (!await repository.SkillExistsAsync(skillId, cancellationToken))
            {
                return PlanResult<PlannedCollection<SkillEntry, CandidateSkill>>.Fail(
                    UpdateCandidateStructuredCollectionsErrorCodes.SkillNotFound,
                    "A skill references a taxonomy skill that does not exist.");
            }
        }

        var entries = new List<SkillEntry>(supplied.Count);

        foreach (var input in supplied)
        {
            var existing = aggregate.Skills.FirstOrDefault(skill => skill.SkillId == input.SkillId);

            entries.Add(existing is not null
                ? new SkillEntry(existing, IsNew: false, input)
                : new SkillEntry(
                    CandidateSkill.Create(
                        profileId,
                        input.SkillId,
                        input.Proficiency,
                        input.ExperienceMonths,
                        input.LastUsedDate),
                    IsNew: true,
                    input));
        }

        var targetKeys = entries.Select(entry => entry.Entity.SkillId).ToHashSet();
        var removeKeys = new HashSet<long>();

        if (replaceMode)
        {
            removeKeys = aggregate.Skills
                .Select(skill => skill.SkillId)
                .Where(skillId => !targetKeys.Contains(skillId))
                .ToHashSet();
        }
        else
        {
            foreach (var skillId in patch!.Remove ?? [])
            {
                if (skillId <= 0)
                {
                    return ValidationFailure<PlannedCollection<SkillEntry, CandidateSkill>>(
                        "Skills: a removal key must be a positive taxonomy skill id.");
                }

                removeKeys.Add(skillId);
            }
        }

        var removed = aggregate.Skills.Where(skill => removeKeys.Contains(skill.SkillId)).ToList();

        // A merge keeps every record the request did not address; a replace has already defined the
        // exact set through its supplied records.
        if (!replaceMode)
        {
            foreach (var kept in aggregate.Skills.Where(skill => !removed.Contains(skill)))
            {
                if (!entries.Any(entry => ReferenceEquals(entry.Entity, kept)))
                {
                    entries.Add(new SkillEntry(kept, IsNew: false, Input: null));
                }
            }
        }

        return PlanResult<PlannedCollection<SkillEntry, CandidateSkill>>.Ok(
            new PlannedCollection<SkillEntry, CandidateSkill>(entries, removed, IsPatched: true, IsReplaceMode: replaceMode));
    }

    private PlanResult<PlannedCollection<LanguageEntry, CandidateLanguage>> PlanLanguages(
        CandidateStructuredCollectionsAggregate aggregate,
        UpdateCandidateStructuredCollectionsRequest request)
    {
        if (!request.Languages.IsSpecified)
        {
            return Unchanged(aggregate.Languages, language => new LanguageEntry(language, IsNew: false, Input: null));
        }

        var profileId = aggregate.Profile.Id;
        var patch = request.Languages.Value;
        var supplied = patch?.Replace ?? patch?.Upsert ?? [];
        var replaceMode = patch is null || patch.Replace is not null;

        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        var entries = new List<LanguageEntry>(supplied.Count);

        foreach (var input in supplied)
        {
            var probe = CandidateLanguage.Create(
                profileId,
                input.LanguageCode,
                input.SpeakingLevel,
                input.ReadingLevel,
                input.WritingLevel);

            if (!seenKeys.Add(probe.LanguageCode))
            {
                return ValidationFailure<PlannedCollection<LanguageEntry, CandidateLanguage>>(
                    "Languages: the same language code may only appear once per request.");
            }

            var existing = aggregate.Languages.FirstOrDefault(language =>
                language.LanguageCode == probe.LanguageCode);

            entries.Add(existing is not null
                ? new LanguageEntry(existing, IsNew: false, input)
                : new LanguageEntry(probe, IsNew: true, input));
        }

        var targetKeys = entries
            .Select(entry => entry.Entity.LanguageCode)
            .ToHashSet(StringComparer.Ordinal);
        var removeKeys = new HashSet<string>(StringComparer.Ordinal);

        if (replaceMode)
        {
            removeKeys = aggregate.Languages
                .Select(language => language.LanguageCode)
                .Where(code => !targetKeys.Contains(code))
                .ToHashSet(StringComparer.Ordinal);
        }
        else
        {
            foreach (var key in patch!.Remove ?? [])
            {
                var probe = CandidateLanguage.Create(profileId, key);
                removeKeys.Add(probe.LanguageCode);
            }
        }

        var removed = aggregate.Languages
            .Where(language => removeKeys.Contains(language.LanguageCode))
            .ToList();

        // A merge keeps every record the request did not address; a replace has already defined the
        // exact set through its supplied records.
        if (!replaceMode)
        {
            foreach (var kept in aggregate.Languages.Where(language => !removed.Contains(language)))
            {
                if (!entries.Any(entry => ReferenceEquals(entry.Entity, kept)))
                {
                    entries.Add(new LanguageEntry(kept, IsNew: false, Input: null));
                }
            }
        }

        return PlanResult<PlannedCollection<LanguageEntry, CandidateLanguage>>.Ok(
            new PlannedCollection<LanguageEntry, CandidateLanguage>(entries, removed, IsPatched: true, IsReplaceMode: replaceMode));
    }

    // ---------- Apply ----------

    private async Task ApplyAsync(
        CollectionsPlan plan,
        List<string> appliedCollections,
        CancellationToken cancellationToken)
    {
        if (plan.Occupations.IsPatched)
        {
            await ApplyOccupationsAsync(plan.Occupations, cancellationToken);
            appliedCollections.Add("Occupations");
        }

        if (plan.Educations.IsPatched)
        {
            await ApplyEducationsAsync(plan.Educations, cancellationToken);
            appliedCollections.Add("Educations");
        }

        if (plan.Skills.IsPatched)
        {
            await ApplySkillsAsync(plan.Skills, cancellationToken);
            appliedCollections.Add("Skills");
        }

        if (plan.Languages.IsPatched)
        {
            await ApplyLanguagesAsync(plan.Languages, cancellationToken);
            appliedCollections.Add("Languages");
        }
    }

    private async Task ApplyOccupationsAsync(
        PlannedCollection<OccupationEntry, CandidateOccupation> planned,
        CancellationToken cancellationToken)
    {
        foreach (var removed in planned.Removed)
        {
            await repository.RemoveOccupationAsync(removed, cancellationToken);
        }

        var final = new List<CandidateOccupation>(planned.Entries.Count);
        CandidateOccupation? declaredPrimary = null;

        foreach (var entry in planned.Entries)
        {
            if (!entry.IsNew && entry.Input is not null)
            {
                // Role and specialisation are the merge key, so they identify the record and are not
                // edited; the remaining supplied values are applied to the existing record.
                entry.Entity.UpdateExperience(entry.Input.ExperienceMonths);
                entry.Entity.SetCurrent(entry.Input.IsCurrent);
            }

            final.Add(entry.Entity);

            if (entry.Input?.IsPrimary == true)
            {
                declaredPrimary = entry.Entity;
            }
        }

        foreach (var entry in planned.Entries.Where(item => item.IsNew))
        {
            await repository.AddOccupationAsync(entry.Entity, cancellationToken);
        }

        if (declaredPrimary is not null)
        {
            // Demotes every other record in the same unit of work, so the one-primary invariant
            // holds before the UX_CandidateOccupations_Profile_Primary index is consulted.
            declaredPrimary.MakePrimary(final);
        }
        else if (planned.IsReplaceMode)
        {
            // Replace defines the exact set, so a retained record that is not declared primary is
            // secondary.
            foreach (var other in final.Where(occupation => occupation.IsPrimary))
            {
                other.MakeSecondary();
            }
        }
    }

    private async Task ApplyEducationsAsync(
        PlannedCollection<EducationEntry, CandidateEducation> planned,
        CancellationToken cancellationToken)
    {
        foreach (var removed in planned.Removed)
        {
            await repository.RemoveEducationAsync(removed, cancellationToken);
        }

        var final = new List<CandidateEducation>(planned.Entries.Count);
        CandidateEducation? declaredHighest = null;

        foreach (var entry in planned.Entries)
        {
            if (!entry.IsNew && entry.Input is not null)
            {
                // Level code and course code are the merge key; the descriptive fields are applied.
                entry.Entity.UpdateDetails(
                    entry.Entity.EducationLevelCode,
                    entry.Entity.CourseCode,
                    entry.Input.FieldOfStudy,
                    entry.Input.Institution,
                    entry.Input.CompletionYear);
            }

            final.Add(entry.Entity);

            if (entry.Input?.IsHighest == true)
            {
                declaredHighest = entry.Entity;
            }
        }

        foreach (var entry in planned.Entries.Where(item => item.IsNew))
        {
            await repository.AddEducationAsync(entry.Entity, cancellationToken);
        }

        if (declaredHighest is not null)
        {
            declaredHighest.MakeHighest(final);
        }
        else if (planned.IsReplaceMode)
        {
            // Replace defines the exact set, so a retained record that is not declared highest is not.
            foreach (var other in final.Where(education => education.IsHighest))
            {
                other.ClearHighest();
            }
        }
    }

    private async Task ApplySkillsAsync(
        PlannedCollection<SkillEntry, CandidateSkill> planned,
        CancellationToken cancellationToken)
    {
        foreach (var removed in planned.Removed)
        {
            await repository.RemoveSkillAsync(removed, cancellationToken);
        }

        foreach (var entry in planned.Entries.Where(item => !item.IsNew && item.Input is not null))
        {
            entry.Entity.SetProficiency(entry.Input!.Proficiency);
            entry.Entity.UpdateExperience(entry.Input!.ExperienceMonths);
            entry.Entity.SetLastUsedDate(entry.Input!.LastUsedDate);
        }

        foreach (var entry in planned.Entries.Where(item => item.IsNew))
        {
            await repository.AddSkillAsync(entry.Entity, cancellationToken);
        }
    }

    private async Task ApplyLanguagesAsync(
        PlannedCollection<LanguageEntry, CandidateLanguage> planned,
        CancellationToken cancellationToken)
    {
        foreach (var removed in planned.Removed)
        {
            await repository.RemoveLanguageAsync(removed, cancellationToken);
        }

        foreach (var entry in planned.Entries.Where(item => !item.IsNew && item.Input is not null))
        {
            entry.Entity.UpdateLevels(
                entry.Input!.SpeakingLevel,
                entry.Input!.ReadingLevel,
                entry.Input!.WritingLevel);
        }

        foreach (var entry in planned.Entries.Where(item => item.IsNew))
        {
            await repository.AddLanguageAsync(entry.Entity, cancellationToken);
        }
    }

    // ---------- Projection ----------

    /// <summary>
    /// Projects the resulting state into the same ordered read views the profile query slice
    /// publishes, so the write and read responses cannot drift apart. Collections that were not
    /// patched report their unchanged records.
    /// </summary>
    private static CandidateStructuredCollectionsView ToView(Guid profileId, CollectionsPlan plan) =>
        new(
            ProfileId: profileId,
            Occupations: plan.Occupations.Entries
                .Select(entry => entry.Entity)
                .OrderByDescending(occupation => occupation.IsPrimary)
                .ThenBy(occupation => occupation.RoleId)
                .ThenBy(occupation => occupation.Id)
                .Select(occupation => new CandidateOccupationView(
                    occupation.Id,
                    occupation.RoleId,
                    occupation.SpecialisationId,
                    occupation.IsPrimary,
                    occupation.IsCurrent,
                    occupation.ExperienceMonths,
                    occupation.VerificationStatus))
                .ToList(),
            Educations: plan.Educations.Entries
                .Select(entry => entry.Entity)
                .OrderByDescending(education => education.IsHighest)
                .ThenByDescending(education => education.CompletionYear ?? int.MinValue)
                .ThenBy(education => education.EducationLevelCode, StringComparer.Ordinal)
                .ThenBy(education => education.Id)
                .Select(education => new CandidateEducationView(
                    education.Id,
                    education.EducationLevelCode,
                    education.CourseCode,
                    education.FieldOfStudy,
                    education.Institution,
                    education.CompletionYear,
                    education.IsHighest,
                    education.VerificationStatus))
                .ToList(),
            Skills: plan.Skills.Entries
                .Select(entry => entry.Entity)
                .OrderBy(skill => skill.SkillId)
                .ThenBy(skill => skill.Id)
                .Select(skill => new CandidateSkillView(
                    skill.Id,
                    skill.SkillId,
                    skill.Proficiency,
                    skill.ExperienceMonths,
                    skill.LastUsedDate,
                    skill.VerificationStatus))
                .ToList(),
            Languages: plan.Languages.Entries
                .Select(entry => entry.Entity)
                .OrderBy(language => language.LanguageCode, StringComparer.Ordinal)
                .ThenBy(language => language.Id)
                .Select(language => new CandidateLanguageView(
                    language.Id,
                    language.LanguageCode,
                    language.SpeakingLevel,
                    language.ReadingLevel,
                    language.WritingLevel))
                .ToList());

    // ---------- Helpers ----------

    private UpdateCandidateStructuredCollectionsResult Reject(string message, string? correlationId)
    {
        logger.LogWarning(
            "UpdateCandidateStructuredCollections rejected: {Reason} correlation {CorrelationId}",
            message,
            correlationId ?? "-");

        return UpdateCandidateStructuredCollectionsResult.Fail(
            UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed,
            message);
    }

    private static bool IsAcceptableCorrelationId(string? correlationId)
    {
        if (string.IsNullOrEmpty(correlationId))
            return true;

        if (correlationId.Length > MaxCorrelationIdLength)
            return false;

        return !correlationId.Any(char.IsControl);
    }

    /// <summary>
    /// Logs a stable, non-reversible short reference for a user account id instead of the raw id.
    /// </summary>
    private static string MaskGuid(Guid value) => value.ToString("N")[..8] + "…";

    private static PlanResult<PlannedCollection<TEntry, TEntity>> Unchanged<TEntry, TEntity>(
        IReadOnlyList<TEntity> entities,
        Func<TEntity, TEntry> map) =>
        PlanResult<PlannedCollection<TEntry, TEntity>>.Ok(
            new PlannedCollection<TEntry, TEntity>(
                entities.Select(map).ToList(),
                [],
                IsPatched: false,
                IsReplaceMode: false));

    private static PlanResult<T> ValidationFailure<T>(string message) =>
        PlanResult<T>.Fail(UpdateCandidateStructuredCollectionsErrorCodes.ValidationFailed, message);

    private readonly record struct PlanResult<T>(T? Value, string? ErrorCode, string? ErrorMessage)
    {
        public bool IsSuccess => ErrorCode is null;

        public static PlanResult<T> Ok(T value) => new(value, null, null);

        public static PlanResult<T> Fail(string errorCode, string errorMessage) =>
            new(default, errorCode, errorMessage);
    }

    private sealed record PlannedCollection<TEntry, TEntity>(
        IReadOnlyList<TEntry> Entries,
        IReadOnlyList<TEntity> Removed,
        bool IsPatched,
        bool IsReplaceMode);

    private sealed record CollectionsPlan(
        PlannedCollection<OccupationEntry, CandidateOccupation> Occupations,
        PlannedCollection<EducationEntry, CandidateEducation> Educations,
        PlannedCollection<SkillEntry, CandidateSkill> Skills,
        PlannedCollection<LanguageEntry, CandidateLanguage> Languages);

    private sealed record OccupationEntry(
        CandidateOccupation Entity,
        bool IsNew,
        CandidateOccupationInput? Input);

    private sealed record EducationEntry(
        CandidateEducation Entity,
        bool IsNew,
        CandidateEducationInput? Input);

    private sealed record SkillEntry(CandidateSkill Entity, bool IsNew, CandidateSkillInput? Input);

    private sealed record LanguageEntry(CandidateLanguage Entity, bool IsNew, CandidateLanguageInput? Input);
}
