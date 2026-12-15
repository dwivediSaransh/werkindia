namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Stable machine-readable error codes for the JobLifecycle service.
/// </summary>
public static class JobLifecycleErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string MembershipRequired = "MEMBERSHIP_REQUIRED";
    public const string RoleNotAllowed = "ROLE_NOT_ALLOWED";
    public const string JobPostingNotFound = "JOB_POSTING_NOT_FOUND";
    public const string JobPostingNotDraft = "JOB_POSTING_NOT_DRAFT";
    public const string EntitlementDenied = "ENTITLEMENT_DENIED";
    public const string ModerationNotApproved = "MODERATION_NOT_APPROVED";
    public const string InvalidStateTransition = "INVALID_STATE_TRANSITION";
}
