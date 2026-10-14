using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Application.Features.E08.Implement;

public sealed record ApplyToJobRequest(
    Guid CandidateProfileId,
    Guid JobPostingId,
    ApplicationSource Source = ApplicationSource.JobFeed,
    IReadOnlyList<ScreeningAnswerSubmission>? ScreeningAnswers = null,
    string? CandidateSnapshotJson = null,
    string? JobSnapshotJson = null
);

public sealed class ApplyToJobResult
{
    public bool IsSuccess { get; }
    public Guid? ApplicationId { get; }
    public ApplicationStatus? Status { get; }
    public bool IsDuplicate { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }

    private ApplyToJobResult(
        bool isSuccess,
        Guid? applicationId,
        ApplicationStatus? status,
        bool isDuplicate,
        string? errorCode,
        string? errorMessage)
    {
        IsSuccess = isSuccess;
        ApplicationId = applicationId;
        Status = status;
        IsDuplicate = isDuplicate;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    public static ApplyToJobResult Ok(Guid applicationId, ApplicationStatus status) =>
        new(true, applicationId, status, false, null, null);

    public static ApplyToJobResult Duplicate(Guid existingApplicationId, ApplicationStatus status) =>
        new(true, existingApplicationId, status, true, ApplicationErrorCodes.AlreadyApplied, "Candidate has already applied for this job.");

    public static ApplyToJobResult Fail(string errorCode, string errorMessage) =>
        new(false, null, null, false, errorCode, errorMessage);
}
