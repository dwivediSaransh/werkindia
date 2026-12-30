using System;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// A skill requirement for a JobPosting. One posting can carry multiple skill requirements.
/// References the canonical Skill taxonomy entity with RequirementLevel and ApplicationGate.
/// </summary>
public sealed class JobSkillRequirement
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    public long SkillId { get; private set; }
    public Skill Skill { get; private set; } = default!;
    public string? MinProficiency { get; private set; }
    public int? MinMonthsExperience { get; private set; }

    public RequirementLevel Level { get; private set; }
    public ApplicationGate ApplicationGate { get; private set; }

    private JobSkillRequirement() { }

    public static JobSkillRequirement Create(
        Guid jobPostingId,
        long skillId,
        RequirementLevel level = RequirementLevel.Required,
        ApplicationGate applicationGate = ApplicationGate.Warn,
        string? minProficiency = null,
        int? minMonthsExperience = null)
    {
        var requirement = new JobSkillRequirement
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            SkillId = skillId,
            Level = level,
            ApplicationGate = applicationGate
        };
        requirement.SetMinimums(minProficiency, minMonthsExperience);
        return requirement;
    }

    public void Update(
        long skillId,
        RequirementLevel level,
        ApplicationGate applicationGate)
    {
        SkillId = skillId;
        Level = level;
        ApplicationGate = applicationGate;
    }

    public void SetMinimums(string? minProficiency, int? minMonthsExperience)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(minMonthsExperience ?? 0, 0, nameof(minMonthsExperience));
        MinProficiency = JobRequirementProficiency.Normalise(minProficiency, 30, nameof(minProficiency));
        MinMonthsExperience = minMonthsExperience;
    }
}
