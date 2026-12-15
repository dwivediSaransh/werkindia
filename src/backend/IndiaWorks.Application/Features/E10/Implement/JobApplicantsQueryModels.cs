using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E10.Implement;

public static class JobApplicantsErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string JobNotFound = "JOB_NOT_FOUND";
    public const string OrganisationNotFound = "ORGANISATION_NOT_FOUND";
}

public sealed record JobApplicantsQueryRequest(
    Guid OrganisationId,
    Guid JobPostingId,
    Guid? CallerUserId = null,
    int First = 20,
    int Skip = 0,
    string? After = null,
    string? Status = null,
    string? Stage = null
);

public sealed record MaskedCandidateCardDto(
    Guid CandidateProfileId,
    string DisplayName,
    bool AlreadyUnlocked,
    string? ContactPhone,
    string? ContactEmail,
    string RelationshipStage,
    int NotesCount,
    IReadOnlyList<string> Tags
);

public sealed record ScreeningAnswerSummaryDto(
    string RequirementKey,
    string? AnswerJson,
    string EvaluationStatus
);

public sealed record JobApplicantItemDto(
    Guid ApplicationId,
    Guid JobPostingId,
    DateTime AppliedAt,
    string Status,
    MaskedCandidateCardDto Candidate,
    IReadOnlyList<ScreeningAnswerSummaryDto> RequirementAnswers
);

public sealed class JobApplicantsQueryResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public IReadOnlyList<JobApplicantItemDto> Items { get; }
    public int TotalCount { get; }
    public bool HasNextPage { get; }
    public string? EndCursor { get; }

    private JobApplicantsQueryResult(
        bool isSuccess,
        string? errorCode,
        string? errorMessage,
        IReadOnlyList<JobApplicantItemDto> items,
        int totalCount,
        bool hasNextPage,
        string? endCursor)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        Items = items;
        TotalCount = totalCount;
        HasNextPage = hasNextPage;
        EndCursor = endCursor;
    }

    public static JobApplicantsQueryResult Success(
        IReadOnlyList<JobApplicantItemDto> items,
        int totalCount,
        bool hasNextPage,
        string? endCursor) =>
        new(true, null, null, items, totalCount, hasNextPage, endCursor);

    public static JobApplicantsQueryResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, Array.Empty<JobApplicantItemDto>(), 0, false, null);
}
