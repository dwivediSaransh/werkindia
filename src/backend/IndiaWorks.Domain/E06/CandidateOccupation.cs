using System;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E06;

/// <summary>
/// A candidate's occupation record: the canonical taxonomy role (plus optional
/// specialisation) the candidate works or has worked in.
///
/// A candidate profile owns many occupation records. Experience months and the
/// current flag are per record; exactly one record may be the primary occupation.
/// </summary>
public sealed class CandidateOccupation
{
    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public long RoleId { get; private set; }
    public Role? Role { get; private set; }

    public long? SpecialisationId { get; private set; }
    public Specialisation? Specialisation { get; private set; }

    public bool IsPrimary { get; private set; }
    public bool IsCurrent { get; private set; }
    public int ExperienceMonths { get; private set; }
    public VerificationStatus VerificationStatus { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CandidateOccupation() { }

    public static CandidateOccupation Create(
        Guid candidateProfileId,
        long roleId,
        long? specialisationId = null,
        int experienceMonths = 0,
        bool isPrimary = false,
        bool isCurrent = false,
        VerificationStatus verificationStatus = VerificationStatus.Unverified)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        if (roleId <= 0)
            throw new ArgumentOutOfRangeException(nameof(roleId), "RoleId must be a positive taxonomy role id.");

        if (experienceMonths < 0)
            throw new ArgumentOutOfRangeException(nameof(experienceMonths), "ExperienceMonths must not be negative.");

        if (specialisationId.HasValue && specialisationId.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(specialisationId), "SpecialisationId must be a positive taxonomy specialisation id when supplied.");

        return new CandidateOccupation
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            RoleId = roleId,
            SpecialisationId = specialisationId,
            IsPrimary = isPrimary,
            IsCurrent = isCurrent,
            ExperienceMonths = experienceMonths,
            VerificationStatus = verificationStatus,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    /// <summary>
    /// Marks this record as the candidate's primary occupation. Because only one
    /// record may be primary, pass the candidate's other records so they are
    /// demoted in the same unit of work.
    /// </summary>
    public void MakePrimary(IEnumerable<CandidateOccupation>? otherOccupations = null)
    {
        if (otherOccupations is not null)
        {
            foreach (var other in otherOccupations)
            {
                if (!ReferenceEquals(other, this))
                    other.IsPrimary = false;
            }
        }

        IsPrimary = true;
        Touch();
    }

    public void MakeSecondary()
    {
        IsPrimary = false;
        Touch();
    }

    public void SetCurrent(bool isCurrent)
    {
        IsCurrent = isCurrent;
        Touch();
    }

    public void UpdateExperience(int experienceMonths)
    {
        if (experienceMonths < 0)
            throw new ArgumentOutOfRangeException(nameof(experienceMonths), "ExperienceMonths must not be negative.");

        ExperienceMonths = experienceMonths;
        Touch();
    }

    public void SetSpecialisation(long? specialisationId)
    {
        if (specialisationId.HasValue && specialisationId.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(specialisationId), "SpecialisationId must be a positive taxonomy specialisation id when supplied.");

        SpecialisationId = specialisationId;
        Touch();
    }

    public void SetVerificationStatus(VerificationStatus status)
    {
        VerificationStatus = status;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
