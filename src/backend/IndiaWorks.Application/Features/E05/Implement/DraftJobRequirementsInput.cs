using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public sealed record DraftJobRequirementsInput(
    DraftExperienceRequirementInput? Experience = null,
    IReadOnlyList<DraftEducationRequirementInput>? Education = null,
    IReadOnlyList<DraftLanguageRequirementInput>? Languages = null,
    IReadOnlyList<DraftSkillRequirementInput>? Skills = null,
    IReadOnlyList<DraftTaxonomyRequirementInput>? Credentials = null,
    IReadOnlyList<DraftTaxonomyRequirementInput>? Assets = null);

public enum DraftExperiencePolicy { Any, Fresher, Experienced }

public sealed record DraftExperienceRequirementInput(
    DraftExperiencePolicy Policy,
    int? MinMonths = null,
    int? MaxMonths = null,
    RequirementLevel Level = RequirementLevel.Required,
    ApplicationGate Gate = ApplicationGate.Warn);

public sealed record DraftEducationRequirementInput(
    string EducationLevelCode,
    string? CourseCode = null,
    RequirementLevel Level = RequirementLevel.Required,
    ApplicationGate Gate = ApplicationGate.Warn);

public sealed record DraftLanguageRequirementInput(
    string LanguageCode,
    string? MinProficiency = null,
    RequirementLevel Level = RequirementLevel.Required,
    ApplicationGate Gate = ApplicationGate.Warn);

public sealed record DraftSkillRequirementInput(
    long SkillId,
    string? MinProficiency = null,
    int? MinMonthsExperience = null,
    RequirementLevel Level = RequirementLevel.Required,
    ApplicationGate Gate = ApplicationGate.Warn);

public sealed record DraftTaxonomyRequirementInput(
    long TaxonomyId,
    RequirementLevel Level = RequirementLevel.Required,
    ApplicationGate Gate = ApplicationGate.Warn);
