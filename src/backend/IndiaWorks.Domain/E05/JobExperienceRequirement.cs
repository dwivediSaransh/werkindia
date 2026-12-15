using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Experience policy for a JobPosting. One posting carries one experience requirement.
/// Models policy/min/max months with RequirementLevel and ApplicationGate.
/// </summary>
public sealed class JobExperienceRequirement
{
    public Guid JobPostingId { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    public string Policy { get; private set; } = default!;
    public int? MinMonths { get; private set; }
    public int? MaxMonths { get; private set; }
    public RequirementLevel Level { get; private set; }
    public ApplicationGate ApplicationGate { get; private set; }

    private JobExperienceRequirement() { }

    public static JobExperienceRequirement Create(
        Guid jobPostingId,
        string policy,
        int? minMonths = null,
        int? maxMonths = null,
        RequirementLevel level = RequirementLevel.Required,
        ApplicationGate applicationGate = ApplicationGate.Warn)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(policy);
        if (minMonths.HasValue && minMonths.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(minMonths), "Min months cannot be negative.");
        if (maxMonths.HasValue && maxMonths.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(maxMonths), "Max months cannot be negative.");
        if (minMonths.HasValue && maxMonths.HasValue && minMonths > maxMonths)
            throw new ArgumentException("Min months cannot exceed max months.", nameof(minMonths));

        return new JobExperienceRequirement
        {
            JobPostingId = jobPostingId,
            Policy = policy.Trim(),
            MinMonths = minMonths,
            MaxMonths = maxMonths,
            Level = level,
            ApplicationGate = applicationGate
        };
    }

    public void Update(
        string policy,
        int? minMonths,
        int? maxMonths,
        RequirementLevel level,
        ApplicationGate applicationGate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(policy);
        if (minMonths.HasValue && minMonths.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(minMonths), "Min months cannot be negative.");
        if (maxMonths.HasValue && maxMonths.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(maxMonths), "Max months cannot be negative.");
        if (minMonths.HasValue && maxMonths.HasValue && minMonths > maxMonths)
            throw new ArgumentException("Min months cannot exceed max months.", nameof(minMonths));

        Policy = policy.Trim();
        MinMonths = minMonths;
        MaxMonths = maxMonths;
        Level = level;
        ApplicationGate = applicationGate;
    }
}