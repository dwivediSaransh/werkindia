namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
///Stable machine-readable error codes for the ValidateJobPublication service.
/// </summary>
public static class ValidateJobPublicationErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string JobPostingNotFound = "JOB_POSTING_NOT_FOUND";
    public const string JobPostingNotDraft = "JOB_POSTING_NOT_DRAFT";
    public const string OrganisationNotFound = "ORGANISATION_NOT_FOUND";
    public const string MembershipRequired = "MEMBERSHIP_REQUIRED";
    public const string RoleNotAllowed = "ROLE_NOT_ALLOWED";
    public const string PrimaryLocationRequired = "PRIMARY_LOCATION_REQUIRED";
    public const string ExpiredClosingDate = "EXPIRED_CLOSING_DATE";
    public const string InvalidCompensation = "INVALID_COMPENSATION";
    public const string InvalidVacancyCount = "INVALID_VACANCY_COUNT";
    public const string RequiredCredentialMissing = "REQUIRED_CREDENTIAL_MISSING";
    public const string RequiredEducationMissing = "REQUIRED_EDUCATION_MISSING";
    public const string RequiredSkillMissing = "REQUIRED_SKILL_MISSING";
    public const string RequiredLanguageMissing = "REQUIRED_LANGUAGE_MISSING";
    public const string RequiredExperienceMissing = "REQUIRED_EXPERIENCE_MISSING";
}