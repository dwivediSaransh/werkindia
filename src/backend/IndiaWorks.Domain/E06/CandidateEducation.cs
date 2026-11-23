using System;
using IndiaWorks.Domain.E02;

namespace IndiaWorks.Domain.E06;

/// <summary>
/// A structured education record for a candidate profile: the education level
/// code (plus optional course/field/institution) and completion year.
///
/// A candidate profile owns many education records; exactly one may be the
/// highest completed education. Verification reuses the E02 verification
/// lifecycle rather than introducing a parallel verified flag concept.
/// </summary>
public sealed class CandidateEducation
{
    private const int EducationLevelCodeMaxLength = 30;
    private const int CourseCodeMaxLength = 60;
    private const int FieldOfStudyMaxLength = 150;
    private const int InstitutionMaxLength = 250;

    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public string EducationLevelCode { get; private set; } = default!;
    public string? CourseCode { get; private set; }
    public string? FieldOfStudy { get; private set; }
    public string? Institution { get; private set; }
    public int? CompletionYear { get; private set; }
    public bool IsHighest { get; private set; }
    public VerificationStatus VerificationStatus { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CandidateEducation() { }

    public static CandidateEducation Create(
        Guid candidateProfileId,
        string educationLevelCode,
        string? courseCode = null,
        string? fieldOfStudy = null,
        string? institution = null,
        int? completionYear = null,
        bool isHighest = false,
        VerificationStatus verificationStatus = VerificationStatus.Unverified)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        return new CandidateEducation
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            EducationLevelCode = NormaliseCode(educationLevelCode, nameof(educationLevelCode), EducationLevelCodeMaxLength),
            CourseCode = NormaliseOptionalCode(courseCode, nameof(courseCode), CourseCodeMaxLength),
            FieldOfStudy = NormaliseOptionalText(fieldOfStudy, nameof(fieldOfStudy), FieldOfStudyMaxLength),
            Institution = NormaliseOptionalText(institution, nameof(institution), InstitutionMaxLength),
            CompletionYear = ValidateCompletionYear(completionYear, nameof(completionYear)),
            IsHighest = isHighest,
            VerificationStatus = verificationStatus,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    /// <summary>
    /// Marks this record as the candidate's highest education. Because only one
    /// record may be the highest, pass the candidate's other records so they are
    /// demoted in the same unit of work.
    /// </summary>
    public void MakeHighest(IEnumerable<CandidateEducation>? otherEducations = null)
    {
        if (otherEducations is not null)
        {
            foreach (var other in otherEducations)
            {
                if (!ReferenceEquals(other, this))
                    other.IsHighest = false;
            }
        }

        IsHighest = true;
        Touch();
    }

    public void ClearHighest()
    {
        IsHighest = false;
        Touch();
    }

    public void UpdateDetails(
        string educationLevelCode,
        string? courseCode,
        string? fieldOfStudy,
        string? institution,
        int? completionYear)
    {
        // Normalise and validate every input before mutating so a rejected value
        // cannot leave the record partially updated.
        var normalisedLevelCode = NormaliseCode(educationLevelCode, nameof(educationLevelCode), EducationLevelCodeMaxLength);
        var normalisedCourseCode = NormaliseOptionalCode(courseCode, nameof(courseCode), CourseCodeMaxLength);
        var normalisedFieldOfStudy = NormaliseOptionalText(fieldOfStudy, nameof(fieldOfStudy), FieldOfStudyMaxLength);
        var normalisedInstitution = NormaliseOptionalText(institution, nameof(institution), InstitutionMaxLength);
        var validatedYear = ValidateCompletionYear(completionYear, nameof(completionYear));

        EducationLevelCode = normalisedLevelCode;
        CourseCode = normalisedCourseCode;
        FieldOfStudy = normalisedFieldOfStudy;
        Institution = normalisedInstitution;
        CompletionYear = validatedYear;
        Touch();
    }

    public void SetCompletionYear(int? completionYear)
    {
        CompletionYear = ValidateCompletionYear(completionYear, nameof(completionYear));
        Touch();
    }

    public void SetVerificationStatus(VerificationStatus status)
    {
        VerificationStatus = status;
        Touch();
    }

    private static string NormaliseCode(string value, string parameterName, int maxLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Value must be at most {maxLength} characters.");

        return trimmed.ToUpperInvariant();
    }

    private static string? NormaliseOptionalCode(string? value, string parameterName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Value must be at most {maxLength} characters.");

        return trimmed.ToUpperInvariant();
    }

    private static string? NormaliseOptionalText(string? value, string parameterName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Value must be at most {maxLength} characters.");

        return trimmed;
    }

    private static int? ValidateCompletionYear(int? completionYear, string parameterName)
    {
        if (!completionYear.HasValue)
            return null;

        // Bounded to the SQL SMALLINT column range and a plausible completion window.
        if (completionYear.Value < 1950 || completionYear.Value > 2100)
            throw new ArgumentOutOfRangeException(parameterName, "CompletionYear must be between 1950 and 2100.");

        return completionYear;
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
