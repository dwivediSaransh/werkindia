namespace IndiaWorks.Application.Features.E13.Add;

/// <summary>
///Stable machine-readable error codes for the AddJobModerationReview service.
/// </summary>
public static class AddJobModerationReviewErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string MembershipRequired = "MEMBERSHIP_REQUIRED";
    public const string RoleNotAllowed = "ROLE_NOT_ALLOWED";
    public const string JobPostingNotFound = "JOB_POSTING_NOT_FOUND";
    public const string SelfModerationNotAllowed = "SELF_MODERATION_NOT_ALLOWED";
    public const string ReviewAlreadyExists = "REVIEW_ALREADY_EXISTS";
    public const string ReasonRequired = "REASON_REQUIRED";
}