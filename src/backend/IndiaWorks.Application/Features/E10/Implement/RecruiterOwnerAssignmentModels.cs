using System;

namespace IndiaWorks.Application.Features.E10.Implement;

public static class RecruiterOwnerErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string RoleNotAllowed = "ROLE_NOT_ALLOWED";
    public const string MembershipInactive = "MEMBERSHIP_INACTIVE";
    public const string CandidateBlocked = "CANDIDATE_BLOCKED";
}

public sealed record AssignRecruiterOwnerRequest(
    Guid OrganisationId,
    Guid CandidateProfileId,
    Guid? OwnerUserAccountId,
    Guid? CallerUserId = null
);

public sealed record ReassignRemovedMemberRelationshipsRequest(
    Guid OrganisationId,
    Guid RemovedUserAccountId,
    Guid? ReplacementUserAccountId = null,
    Guid? CallerUserId = null
);

public sealed class RecruiterOwnerAssignmentResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public RecruitingRelationshipDto? Relationship { get; }

    private RecruiterOwnerAssignmentResult(
        bool isSuccess,
        string? errorCode,
        string? errorMessage,
        RecruitingRelationshipDto? relationship)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        Relationship = relationship;
    }

    public static RecruiterOwnerAssignmentResult Success(RecruitingRelationshipDto relationship) =>
        new(true, null, null, relationship);

    public static RecruiterOwnerAssignmentResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, null);
}

public sealed class ReassignMemberRelationshipsResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public int AffectedCount { get; }
    public Guid? NewOwnerUserAccountId { get; }

    private ReassignMemberRelationshipsResult(
        bool isSuccess,
        string? errorCode,
        string? errorMessage,
        int affectedCount,
        Guid? newOwnerUserAccountId)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        AffectedCount = affectedCount;
        NewOwnerUserAccountId = newOwnerUserAccountId;
    }

    public static ReassignMemberRelationshipsResult Success(int affectedCount, Guid? newOwnerUserAccountId) =>
        new(true, null, null, affectedCount, newOwnerUserAccountId);

    public static ReassignMemberRelationshipsResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, 0, null);
}
