namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
///Stable machine-readable error codes for the CreateJobDraft service.
/// </summary>
public static class CreateJobDraftErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string OrganisationNotFound = "ORGANISATION_NOT_FOUND";
    public const string MembershipRequired = "MEMBERSHIP_REQUIRED";
    public const string RoleNotAllowed = "ROLE_NOT_ALLOWED";
    public const string RoleNotFound = "ROLE_NOT_FOUND";
    public const string SpecialisationNotFound = "SPECIALISATION_NOT_FOUND";
    public const string WorkContextNotFound = "WORK_CONTEXT_NOT_FOUND";
}