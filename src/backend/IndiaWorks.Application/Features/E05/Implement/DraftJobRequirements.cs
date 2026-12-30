using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

internal static class DraftJobRequirements
{
    private const int MaxItemsPerCollection = 200;

    public static bool HasPatch(DraftJobRequirementsInput? input)
        => input is { Experience: not null } or { Education: not null }
            or { Languages: not null } or { Skills: not null }
            or { Credentials: not null } or { Assets: not null };

    public static async Task<(string Field, string Message)?> GetErrorAsync(
        DraftJobRequirementsInput input,
        IJobDraftRequirementReferences references,
        CancellationToken cancellationToken)
    {
        if (input.Experience is { } experience && !ValidExperience(experience))
            return ("requirements.experience", "Choose a valid experience policy and range.");

        if (!ValidCollection(input.Education, row => (Code(row.EducationLevelCode), OptionalCode(row.CourseCode)),
                row => ValidCode(row.EducationLevelCode, 30) && ValidOptionalCode(row.CourseCode, 50) &&
                    ValidGate(row.Level, row.Gate)))
            return ("requirements.education", "Choose distinct education requirements with valid codes and application gates.");

        if (!ValidCollection(input.Languages, row => Code(row.LanguageCode),
                row => ValidCode(row.LanguageCode, 10) && ValidOptionalCode(row.MinProficiency, 20) &&
                    ValidGate(row.Level, row.Gate)))
            return ("requirements.languages", "Choose distinct languages with valid proficiency codes and application gates.");

        if (!ValidCollection(input.Skills, row => row.SkillId,
                row => row.SkillId > 0 && ValidOptionalCode(row.MinProficiency, 30) &&
                    row.MinMonthsExperience is not < 0 && ValidGate(row.Level, row.Gate)))
            return ("requirements.skills", "Choose distinct skills with valid minimums and application gates.");

        if (!ValidCollection(input.Credentials, row => row.TaxonomyId, ValidReference))
            return ("requirements.credentials", "Choose distinct credentials with valid application gates.");

        if (!ValidCollection(input.Assets, row => row.TaxonomyId, ValidReference))
            return ("requirements.assets", "Choose distinct assets with valid application gates.");

        var skills = input.Skills?.Select(row => row.SkillId).ToArray() ?? [];
        var credentials = input.Credentials?.Select(row => row.TaxonomyId).ToArray() ?? [];
        var assets = input.Assets?.Select(row => row.TaxonomyId).ToArray() ?? [];
        if (skills.Length + credentials.Length + assets.Length > 0 &&
            !await references.AreActiveAsync(skills, credentials, assets, cancellationToken))
            return ("requirements", "Choose active skill, credential and asset references.");

        return null;
    }

    public static void Apply(JobPosting job, DraftJobRequirementsInput input, Action<object>? trackAdded = null)
    {
        if (input.Experience is { } experience)
            ApplyExperience(job, experience, trackAdded);

        Replace(job.JobEducationRequirements,
            input.Education?.Select(row => JobEducationRequirement.Create(job.Id,
                Code(row.EducationLevelCode), OptionalCode(row.CourseCode), row.Level, row.Gate)),
            row => (Code(row.EducationLevelCode), OptionalCode(row.CourseCode)), row => row.Id,
            (row, desired) => row.Update(desired.EducationLevelCode, desired.CourseCode, desired.Level, desired.ApplicationGate),
            trackAdded);

        Replace(job.JobLanguageRequirements,
            input.Languages?.Select(row => JobLanguageRequirement.Create(job.Id,
                row.LanguageCode, row.Level, row.Gate, row.MinProficiency)),
            row => Code(row.LanguageCode), row => row.Id, (row, desired) =>
            {
                row.Update(desired.LanguageCode, desired.Level, desired.ApplicationGate);
                row.SetMinimumProficiency(desired.MinProficiency);
            }, trackAdded);

        Replace(job.JobSkillRequirements,
            input.Skills?.Select(row => JobSkillRequirement.Create(job.Id,
                row.SkillId, row.Level, row.Gate, row.MinProficiency, row.MinMonthsExperience)),
            row => row.SkillId, row => row.Id, (row, desired) =>
            {
                row.Update(desired.SkillId, desired.Level, desired.ApplicationGate);
                row.SetMinimums(desired.MinProficiency, desired.MinMonthsExperience);
            }, trackAdded);

        Replace(job.JobCredentialRequirements,
            input.Credentials?.Select(row => JobCredentialRequirement.Create(job.Id, row.TaxonomyId, row.Level, row.Gate)),
            row => row.CredentialTypeId, row => row.Id,
            (row, desired) => row.Update(desired.CredentialTypeId, desired.Level, desired.ApplicationGate), trackAdded);

        Replace(job.JobAssetRequirements,
            input.Assets?.Select(row => JobAssetRequirement.Create(job.Id, row.TaxonomyId, row.Level, row.Gate)),
            row => row.AssetTypeId, row => row.Id,
            (row, desired) => row.Update(desired.AssetTypeId, desired.Level, desired.ApplicationGate), trackAdded);
    }

    private static void ApplyExperience(
        JobPosting job, DraftExperienceRequirementInput input, Action<object>? trackAdded)
    {
        var current = job.JobExperienceRequirements.SingleOrDefault();
        if (input.Policy == DraftExperiencePolicy.Any)
        {
            if (current is not null)
                job.JobExperienceRequirements.Remove(current);
            return;
        }

        var policy = input.Policy.ToString().ToUpperInvariant();
        var minimum = input.Policy == DraftExperiencePolicy.Fresher ? 0 : input.MinMonths;
        if (current is not null)
        {
            current.Update(policy, minimum, input.MaxMonths, input.Level, input.Gate);
            return;
        }

        var added = JobExperienceRequirement.Create(job.Id, policy, minimum, input.MaxMonths, input.Level, input.Gate);
        job.JobExperienceRequirements.Add(added);
        trackAdded?.Invoke(added);
    }

    private static void Replace<T, TKey>(ICollection<T> current, IEnumerable<T>? desired,
        Func<T, TKey> key, Func<T, Guid> id, Action<T, T> update, Action<object>? trackAdded)
        where T : class where TKey : notnull
    {
        if (desired is null)
            return;

        var remaining = desired.ToDictionary(key);
        // A consistent order retains the same row if older data contains duplicate keys.
        foreach (var row in current.OrderBy(id).ToArray())
        {
            if (remaining.Remove(key(row), out var replacement))
                update(row, replacement);
            else
                current.Remove(row);
        }

        foreach (var row in remaining.Values)
        {
            current.Add(row);
            trackAdded?.Invoke(row);
        }
    }

    private static bool ValidCollection<T, TKey>(
        IReadOnlyList<T>? rows, Func<T, TKey> key, Func<T, bool> validate) where T : class
        => rows is null || (rows.Count <= MaxItemsPerCollection &&
            rows.All(row => row is not null && validate(row)) &&
            rows.Select(key).Distinct().Count() == rows.Count);

    private static bool ValidExperience(DraftExperienceRequirementInput input)
    {
        if (!ValidGate(input.Level, input.Gate))
            return false;

        return input.Policy switch
        {
            DraftExperiencePolicy.Any => input.MinMonths is null && input.MaxMonths is null && input.Gate != ApplicationGate.Block,
            DraftExperiencePolicy.Fresher => input.MinMonths is null or 0 && input.MaxMonths is null,
            DraftExperiencePolicy.Experienced => input.MinMonths is > 0 &&
                (input.MaxMonths is null || input.MaxMonths >= input.MinMonths),
            _ => false
        };
    }

    private static bool ValidReference(DraftTaxonomyRequirementInput value)
        => value.TaxonomyId > 0 && ValidGate(value.Level, value.Gate);

    private static bool ValidGate(RequirementLevel level, ApplicationGate gate)
        => Enum.IsDefined(level) && Enum.IsDefined(gate) &&
            (gate != ApplicationGate.Block || level == RequirementLevel.Required);

    private static bool ValidCode(string? code, int maxLength)
        => !string.IsNullOrWhiteSpace(code) && code.Trim().Length <= maxLength;

    private static bool ValidOptionalCode(string? code, int maxLength)
        => string.IsNullOrWhiteSpace(code) || code.Trim().Length <= maxLength;

    private static string Code(string value) => value.Trim().ToUpperInvariant();

    private static string? OptionalCode(string? value) => string.IsNullOrWhiteSpace(value) ? null : Code(value);
}
