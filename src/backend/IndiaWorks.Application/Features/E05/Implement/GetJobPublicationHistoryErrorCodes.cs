namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Stable machine-readable error codes for the GetJobPublicationHistory service.
/// </summary>
public static class GetJobPublicationHistoryErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string JobPostingNotFound = "JOB_POSTING_NOT_FOUND";
    public const string MembershipRequired = "MEMBERSHIP_REQUIRED";
    public const string RoleNotAllowed = "ROLE_NOT_ALLOWED";
}
