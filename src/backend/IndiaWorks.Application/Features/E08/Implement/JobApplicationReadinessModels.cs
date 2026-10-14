using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E08.Implement;

public static class ApplicationErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string JobNotOpen = "JOB_NOT_OPEN";
    public const string HardRequirementMissing = "HARD_REQUIREMENT_MISSING";
    public const string AlreadyApplied = "ALREADY_APPLIED";
    public const string CandidateNotFound = "CANDIDATE_NOT_FOUND";
    public const string JobNotFound = "JOB_NOT_FOUND";
}

public sealed record ScreeningAnswerSubmission(
    string RequirementKey,
    string? AnswerJson = null,
    string? EvaluationStatus = "Pass"
);

public sealed record PrepareJobApplicationRequest(
    Guid CandidateProfileId,
    Guid JobPostingId,
    IReadOnlyList<ScreeningAnswerSubmission>? ScreeningAnswers = null
);

public sealed class JobApplicationReadinessResult
{
    public bool IsSuccess { get; }
    public bool IsReady { get; }
    public bool HasAlreadyApplied { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public IReadOnlyList<string> HardBlocks { get; }
    public IReadOnlyList<string> Warnings { get; }
    public IReadOnlyList<string> MissingFields { get; }
    public IReadOnlyList<string> RequiredJustInTimeFields { get; }
    public string? JobTitle { get; }
    public Guid? OrganisationId { get; }

    public JobApplicationReadinessResult(
        bool isSuccess,
        bool isReady,
        bool hasAlreadyApplied,
        string? errorCode,
        string? errorMessage,
        IReadOnlyList<string> hardBlocks,
        IReadOnlyList<string> warnings,
        IReadOnlyList<string> missingFields,
        IReadOnlyList<string> requiredJustInTimeFields,
        string? jobTitle = null,
        Guid? organisationId = null)
    {
        IsSuccess = isSuccess;
        IsReady = isReady;
        HasAlreadyApplied = hasAlreadyApplied;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        HardBlocks = hardBlocks ?? Array.Empty<string>();
        Warnings = warnings ?? Array.Empty<string>();
        MissingFields = missingFields ?? Array.Empty<string>();
        RequiredJustInTimeFields = requiredJustInTimeFields ?? Array.Empty<string>();
        JobTitle = jobTitle;
        OrganisationId = organisationId;
    }

    public static JobApplicationReadinessResult Ready(
        IReadOnlyList<string> warnings,
        IReadOnlyList<string> missingFields,
        IReadOnlyList<string> requiredJustInTimeFields,
        string jobTitle,
        Guid organisationId) =>
        new(true, true, false, null, null, Array.Empty<string>(), warnings, missingFields, requiredJustInTimeFields, jobTitle, organisationId);

    public static JobApplicationReadinessResult Blocked(
        string errorCode,
        string errorMessage,
        IReadOnlyList<string> hardBlocks,
        IReadOnlyList<string> warnings,
        IReadOnlyList<string> missingFields,
        IReadOnlyList<string> requiredJustInTimeFields,
        bool hasAlreadyApplied = false,
        string? jobTitle = null,
        Guid? organisationId = null) =>
        new(false, false, hasAlreadyApplied, errorCode, errorMessage, hardBlocks, warnings, missingFields, requiredJustInTimeFields, jobTitle, organisationId);

    public static JobApplicationReadinessResult AlreadyAppliedResult(string? jobTitle, Guid? organisationId) =>
        new(false, false, true, ApplicationErrorCodes.AlreadyApplied, "Candidate has already applied for this job.",
            new[] { "Application already submitted for this job." }, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), jobTitle, organisationId);
}
