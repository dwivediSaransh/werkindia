using System;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E06;

/// <summary>
/// A skill held by a candidate profile, referencing the canonical E03 taxonomy
/// skill, with a proficiency code, experience months and optional last-used date.
///
/// A candidate records a given taxonomy skill at most once. Verification reuses
/// the E02 verification lifecycle rather than a parallel verified flag.
/// </summary>
public sealed class CandidateSkill
{
    private const int ProficiencyMaxLength = 30;

    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public long SkillId { get; private set; }
    public Skill? Skill { get; private set; }

    public string? Proficiency { get; private set; }
    public int ExperienceMonths { get; private set; }
    public DateOnly? LastUsedDate { get; private set; }
    public VerificationStatus VerificationStatus { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CandidateSkill() { }

    public static CandidateSkill Create(
        Guid candidateProfileId,
        long skillId,
        string? proficiency = null,
        int experienceMonths = 0,
        DateOnly? lastUsedDate = null,
        VerificationStatus verificationStatus = VerificationStatus.Unverified)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        if (skillId <= 0)
            throw new ArgumentOutOfRangeException(nameof(skillId), "SkillId must be a positive taxonomy skill id.");

        if (experienceMonths < 0)
            throw new ArgumentOutOfRangeException(nameof(experienceMonths), "ExperienceMonths must not be negative.");

        return new CandidateSkill
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            SkillId = skillId,
            Proficiency = NormaliseProficiency(proficiency, nameof(proficiency)),
            ExperienceMonths = experienceMonths,
            LastUsedDate = lastUsedDate,
            VerificationStatus = verificationStatus,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    public void SetProficiency(string? proficiency)
    {
        Proficiency = NormaliseProficiency(proficiency, nameof(proficiency));
        Touch();
    }

    public void UpdateExperience(int experienceMonths)
    {
        if (experienceMonths < 0)
            throw new ArgumentOutOfRangeException(nameof(experienceMonths), "ExperienceMonths must not be negative.");

        ExperienceMonths = experienceMonths;
        Touch();
    }

    public void SetLastUsedDate(DateOnly? lastUsedDate)
    {
        LastUsedDate = lastUsedDate;
        Touch();
    }

    public void SetVerificationStatus(VerificationStatus status)
    {
        VerificationStatus = status;
        Touch();
    }

    private static string? NormaliseProficiency(string? proficiency, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(proficiency))
            return null;

        var trimmed = proficiency.Trim();
        if (trimmed.Length > ProficiencyMaxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Proficiency must be at most {ProficiencyMaxLength} characters.");

        return trimmed.ToUpperInvariant();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
