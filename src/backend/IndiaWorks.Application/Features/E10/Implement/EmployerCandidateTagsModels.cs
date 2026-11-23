using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E10.Implement;

public static class EmployerCandidateTagsErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string RelationshipNotFound = "RELATIONSHIP_NOT_FOUND";
    public const string TagNotFound = "TAG_NOT_FOUND";
    public const string TagAlreadyExists = "TAG_ALREADY_EXISTS";
    public const string CandidateBlocked = "CANDIDATE_BLOCKED";
}

public sealed record CreateEmployerCandidateTagRequest(
    Guid OrganisationId,
    string Name,
    Guid? CallerUserId = null
);

public sealed record AssignEmployerCandidateTagRequest(
    Guid? RelationshipId,
    Guid TagId,
    Guid AssignedByUserAccountId,
    Guid? OrganisationId = null,
    Guid? CandidateProfileId = null
);

public sealed record UnassignEmployerCandidateTagRequest(
    Guid? RelationshipId,
    Guid TagId,
    Guid? CallerUserId = null,
    Guid? OrganisationId = null,
    Guid? CandidateProfileId = null
);

public sealed record ListEmployerCandidateTagsRequest(
    Guid OrganisationId,
    Guid? CallerUserId = null
);

public sealed record EmployerCandidateTagDto(
    Guid Id,
    Guid OrganisationId,
    string Name,
    DateTime CreatedAt
);

public sealed record EmployerCandidateTagAssignmentDto(
    Guid RelationshipId,
    Guid TagId,
    string TagName,
    Guid AssignedByUserAccountId,
    DateTime AssignedAt
);

public sealed class CreateEmployerCandidateTagResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public EmployerCandidateTagDto? Tag { get; }

    private CreateEmployerCandidateTagResult(
        bool isSuccess,
        string? errorCode,
        string? errorMessage,
        EmployerCandidateTagDto? tag)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        Tag = tag;
    }

    public static CreateEmployerCandidateTagResult Success(EmployerCandidateTagDto tag) =>
        new(true, null, null, tag);

    public static CreateEmployerCandidateTagResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, null);
}

public sealed class AssignEmployerCandidateTagResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public EmployerCandidateTagAssignmentDto? Assignment { get; }

    private AssignEmployerCandidateTagResult(
        bool isSuccess,
        string? errorCode,
        string? errorMessage,
        EmployerCandidateTagAssignmentDto? assignment)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        Assignment = assignment;
    }

    public static AssignEmployerCandidateTagResult Success(EmployerCandidateTagAssignmentDto assignment) =>
        new(true, null, null, assignment);

    public static AssignEmployerCandidateTagResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, null);
}

public sealed class UnassignEmployerCandidateTagResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }

    private UnassignEmployerCandidateTagResult(
        bool isSuccess,
        string? errorCode,
        string? errorMessage)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    public static UnassignEmployerCandidateTagResult Success() =>
        new(true, null, null);

    public static UnassignEmployerCandidateTagResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage);
}

public sealed class ListEmployerCandidateTagsResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public IReadOnlyList<EmployerCandidateTagDto> Tags { get; }

    private ListEmployerCandidateTagsResult(
        bool isSuccess,
        string? errorCode,
        string? errorMessage,
        IReadOnlyList<EmployerCandidateTagDto> tags)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        Tags = tags;
    }

    public static ListEmployerCandidateTagsResult Success(IReadOnlyList<EmployerCandidateTagDto> tags) =>
        new(true, null, null, tags);

    public static ListEmployerCandidateTagsResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, Array.Empty<EmployerCandidateTagDto>());
}
