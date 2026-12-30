using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

internal static class DraftJobRequirements
{
    private const int MaxItemsPerCollection = 200;

    public static async Task<string?> GetErrorAsync(
        DraftJobRequirementsInput input,
        IJobDraftRequirementReferences references,
        CancellationToken cancellationToken)
    {
        if (input.Experience is { } experience && !ValidExperience(experience))
            return "Choose a valid experience policy and range.";

        if (!ValidCollection(input.Education, row => (Code(row.EducationLevelCode), OptionalCode(row.CourseCode)),
                row => ValidCode(row.EducationLevelCode, 30) && ValidOptionalCode(row.CourseCode, 50) &&
                    ValidGate(row.Level, row.Gate)))
            return "Choose distinct education requirements with valid codes and application gates.";

        if (!ValidCollection(input.Languages, row => Code(row.LanguageCode),
                row => ValidCode(row.LanguageCode, 10) && ValidOptionalCode(row.MinProficiency, 20) &&
                    ValidGate(row.Level, row.Gate)))
            return "Choose distinct languages with valid proficiency codes and application gates.";

        if (!ValidCollection(input.Skills, row => row.SkillId,
                row => row.SkillId > 0 && ValidOptionalCode(row.MinProficiency, 30) &&
                    row.MinMonthsExperience is not < 0 && ValidGate(row.Level, row.Gate)))
            return "Choose distinct skills with valid minimums and application gates.";

        if (!ValidCollection(input.Credentials, row => row.TaxonomyId, ValidReference))
            return "Choose distinct credentials with valid application gates.";

        if (!ValidCollection(input.Assets, row => row.TaxonomyId, ValidReference))
            return "Choose distinct assets with valid application gates.";

        var skills = input.Skills?.Select(row => row.SkillId).ToArray() ?? [];
        var credentials = input.Credentials?.Select(row => row.TaxonomyId).ToArray() ?? [];
        var assets = input.Assets?.Select(row => row.TaxonomyId).ToArray() ?? [];
        if (skills.Length + credentials.Length + assets.Length > 0 &&
            !await references.AreActiveAsync(skills, credentials, assets, cancellationToken))
            return "Choose active skill, credential and asset references.";

        return null;
    }

    public static void AddTo(JobPosting job, DraftJobRequirementsInput input)
    {
        if (input.Experience is { Policy: not DraftExperiencePolicy.Any } experience)
        {
            job.JobExperienceRequirements.Add(JobExperienceRequirement.Create(job.Id,
                experience.Policy.ToString().ToUpperInvariant(),
                experience.Policy == DraftExperiencePolicy.Fresher ? 0 : experience.MinMonths,
                experience.MaxMonths, experience.Level, experience.Gate));
        }

        foreach (var row in input.Education ?? [])
            job.JobEducationRequirements.Add(JobEducationRequirement.Create(job.Id,
                Code(row.EducationLevelCode), OptionalCode(row.CourseCode), row.Level, row.Gate));
        foreach (var row in input.Languages ?? [])
            job.JobLanguageRequirements.Add(JobLanguageRequirement.Create(job.Id,
                row.LanguageCode, row.Level, row.Gate, row.MinProficiency));
        foreach (var row in input.Skills ?? [])
            job.JobSkillRequirements.Add(JobSkillRequirement.Create(job.Id,
                row.SkillId, row.Level, row.Gate, row.MinProficiency, row.MinMonthsExperience));
        foreach (var row in input.Credentials ?? [])
            job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, row.TaxonomyId, row.Level, row.Gate));
        foreach (var row in input.Assets ?? [])
            job.JobAssetRequirements.Add(JobAssetRequirement.Create(job.Id, row.TaxonomyId, row.Level, row.Gate));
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
