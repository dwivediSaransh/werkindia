using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Education requirement for a JobPosting. One posting can carry multiple education requirements.
/// Models education level/course with RequirementLevel and ApplicationGate.
/// </summary>
public sealed class JobEducationRequirement
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    public string EducationLevelCode { get; private set; } = default!;
    public string? CourseCode { get; private set; }
    public RequirementLevel Level { get; private set; }
    public ApplicationGate ApplicationGate { get; private set; }

    private JobEducationRequirement() { }

    public static JobEducationRequirement Create(
        Guid jobPostingId,
        string educationLevelCode,
        string? courseCode = null,
        RequirementLevel level = RequirementLevel.Required,
        ApplicationGate applicationGate = ApplicationGate.Warn)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(educationLevelCode);

        return new JobEducationRequirement
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            EducationLevelCode = educationLevelCode.Trim(),
            CourseCode = string.IsNullOrWhiteSpace(courseCode) ? null : courseCode.Trim(),
            Level = level,
            ApplicationGate = applicationGate
        };
    }

    public void Update(
        string educationLevelCode,
        string? courseCode,
        RequirementLevel level,
        ApplicationGate applicationGate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(educationLevelCode);

        EducationLevelCode = educationLevelCode.Trim();
        CourseCode = string.IsNullOrWhiteSpace(courseCode) ? null : courseCode.Trim();
        Level = level;
        ApplicationGate = applicationGate;
    }
}