using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E10.Implement;

public static class RecruitingRelationshipErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string InvalidStageTransition = "INVALID_STAGE_TRANSITION";
    public const string CandidateBlocked = "CANDIDATE_BLOCKED";
}

public sealed record RecruitingRelationshipStageRequest(
    Guid OrganisationId,
    Guid CandidateProfileId,
    string Stage,
    string? Source = null,
    Guid? JobPostingId = null,
    Guid? CandidateApplicationId = null,
    Guid? OwnerUserAccountId = null,
    Guid? CallerUserId = null
);

public sealed record RecruitingRelationshipDto(
    Guid Id,
    Guid OrganisationId,
    Guid CandidateProfileId,
    string Stage,
    string? Source,
    Guid? OwnerUserAccountId,
    DateTime FirstInteractionAt,
    DateTime LastInteractionAt,
    bool DoNotContact,
    bool IsBlocked,
    DateTime? BlockedAt,
    IReadOnlyList<Guid> LinkedJobIds,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public sealed class RecruitingRelationshipStageResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public RecruitingRelationshipDto? Relationship { get; }

    private RecruitingRelationshipStageResult(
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

    public static RecruitingRelationshipStageResult Success(RecruitingRelationshipDto relationship) =>
        new(true, null, null, relationship);

    public static RecruitingRelationshipStageResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, null);
}
