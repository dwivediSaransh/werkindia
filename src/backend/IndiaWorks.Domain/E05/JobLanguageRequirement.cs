using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// A language requirement for a JobPosting. One posting can carry multiple language requirements.
/// Modeled by language code with RequirementLevel and ApplicationGate.
/// </summary>
public sealed class JobLanguageRequirement
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    public string LanguageCode { get; private set; } = default!;
    public string? MinProficiency { get; private set; }
    public RequirementLevel Level { get; private set; }
    public ApplicationGate ApplicationGate { get; private set; }

    private JobLanguageRequirement() { }

    public static JobLanguageRequirement Create(
        Guid jobPostingId,
        string languageCode,
        RequirementLevel level = RequirementLevel.Required,
        ApplicationGate applicationGate = ApplicationGate.Warn,
        string? minProficiency = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);

        return new JobLanguageRequirement
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            LanguageCode = languageCode.Trim().ToUpperInvariant(),
            MinProficiency = JobRequirementProficiency.Normalise(minProficiency, 20, nameof(minProficiency)),
            Level = level,
            ApplicationGate = applicationGate
        };
    }

    public void Update(
        string languageCode,
        RequirementLevel level,
        ApplicationGate applicationGate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);

        LanguageCode = languageCode.Trim().ToUpperInvariant();
        Level = level;
        ApplicationGate = applicationGate;
    }

    public void SetMinimumProficiency(string? minProficiency)
    {
        MinProficiency = JobRequirementProficiency.Normalise(minProficiency, 20, nameof(minProficiency));
    }
}
