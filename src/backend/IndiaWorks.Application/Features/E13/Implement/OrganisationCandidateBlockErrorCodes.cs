namespace IndiaWorks.Application.Features.E13.Implement;

/// <summary>
/// Stable machine-readable error codes for the block/unblock enforcement service.
/// </summary>
public static class OrganisationCandidateBlockErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string RoleNotAllowed = "ROLE_NOT_ALLOWED";
    public const string ActionNotAllowed = "ACTION_NOT_ALLOWED";
}
