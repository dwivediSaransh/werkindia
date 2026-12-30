using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public sealed record DraftJobRequirementDetails(
    DraftExperienceRequirementDetails? Experience,
    IReadOnlyList<DraftEducationRequirementDetails> Education,
    IReadOnlyList<DraftLanguageRequirementDetails> Languages,
    IReadOnlyList<DraftSkillRequirementDetails> Skills,
    IReadOnlyList<DraftTaxonomyRequirementDetails> Credentials,
    IReadOnlyList<DraftTaxonomyRequirementDetails> Assets)
{
    internal static DraftJobRequirementDetails From(JobPosting job)
    {
        var experience = job.JobExperienceRequirements.SingleOrDefault();
        return new(
            experience is null ? null : new(experience.Policy, experience.MinMonths, experience.MaxMonths,
                experience.Level, experience.ApplicationGate),
            job.JobEducationRequirements
                .OrderBy(row => row.EducationLevelCode, StringComparer.Ordinal)
                .ThenBy(row => row.CourseCode, StringComparer.Ordinal)
                .ThenBy(row => row.Id)
                .Select(row => new DraftEducationRequirementDetails(row.EducationLevelCode, row.CourseCode,
                    row.Level, row.ApplicationGate)).ToArray(),
            job.JobLanguageRequirements
                .OrderBy(row => row.LanguageCode, StringComparer.Ordinal).ThenBy(row => row.Id)
                .Select(row => new DraftLanguageRequirementDetails(row.LanguageCode, row.MinProficiency,
                    row.Level, row.ApplicationGate)).ToArray(),
            job.JobSkillRequirements
                .OrderBy(row => row.SkillId).ThenBy(row => row.Id)
                .Select(row => new DraftSkillRequirementDetails(row.SkillId, row.MinProficiency,
                    row.MinMonthsExperience, row.Level, row.ApplicationGate)).ToArray(),
            job.JobCredentialRequirements
                .OrderBy(row => row.CredentialTypeId).ThenBy(row => row.Id)
                .Select(row => new DraftTaxonomyRequirementDetails(row.CredentialTypeId, row.Level, row.ApplicationGate)).ToArray(),
            job.JobAssetRequirements
                .OrderBy(row => row.AssetTypeId).ThenBy(row => row.Id)
                .Select(row => new DraftTaxonomyRequirementDetails(row.AssetTypeId, row.Level, row.ApplicationGate)).ToArray());
    }
}

public sealed record DraftExperienceRequirementDetails(
    string Policy, int? MinMonths, int? MaxMonths, RequirementLevel Level, ApplicationGate Gate);

public sealed record DraftEducationRequirementDetails(
    string EducationLevelCode, string? CourseCode, RequirementLevel Level, ApplicationGate Gate);

public sealed record DraftLanguageRequirementDetails(
    string LanguageCode, string? MinProficiency, RequirementLevel Level, ApplicationGate Gate);

public sealed record DraftSkillRequirementDetails(
    long SkillId, string? MinProficiency, int? MinMonthsExperience, RequirementLevel Level, ApplicationGate Gate);

public sealed record DraftTaxonomyRequirementDetails(long TaxonomyId, RequirementLevel Level, ApplicationGate Gate);
