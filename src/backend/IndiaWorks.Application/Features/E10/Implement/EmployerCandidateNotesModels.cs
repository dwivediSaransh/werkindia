using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E10.Implement;

public static class EmployerCandidateNotesErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string RelationshipNotFound = "RELATIONSHIP_NOT_FOUND";
    public const string CandidateBlocked = "CANDIDATE_BLOCKED";
}

public sealed record CreateEmployerCandidateNoteRequest(
    Guid? RelationshipId,
    Guid AuthorUserAccountId,
    string Note,
    Guid? OrganisationId = null,
    Guid? CandidateProfileId = null
);

public sealed record ListEmployerCandidateNotesRequest(
    Guid? RelationshipId,
    Guid CallerUserId,
    Guid? OrganisationId = null,
    Guid? CandidateProfileId = null
);

public sealed record EmployerCandidateNoteDto(
    Guid Id,
    Guid RelationshipId,
    Guid AuthorUserAccountId,
    string Note,
    DateTime CreatedAt
);

public sealed class CreateEmployerCandidateNoteResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public EmployerCandidateNoteDto? Note { get; }

    private CreateEmployerCandidateNoteResult(
        bool isSuccess,
        string? errorCode,
        string? errorMessage,
        EmployerCandidateNoteDto? note)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        Note = note;
    }

    public static CreateEmployerCandidateNoteResult Success(EmployerCandidateNoteDto note) =>
        new(true, null, null, note);

    public static CreateEmployerCandidateNoteResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, null);
}

public sealed class ListEmployerCandidateNotesResult
{
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public IReadOnlyList<EmployerCandidateNoteDto> Notes { get; }

    private ListEmployerCandidateNotesResult(
        bool isSuccess,
        string? errorCode,
        string? errorMessage,
        IReadOnlyList<EmployerCandidateNoteDto> notes)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        Notes = notes;
    }

    public static ListEmployerCandidateNotesResult Success(IReadOnlyList<EmployerCandidateNoteDto> notes) =>
        new(true, null, null, notes);

    public static ListEmployerCandidateNotesResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, Array.Empty<EmployerCandidateNoteDto>());
}
