using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E09.Implement;

public static class SavedJobErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string NotFound = "NOT_FOUND";
    public const string Forbidden = "FORBIDDEN";
    public const string InvalidCursor = "INVALID_CURSOR";
    public const string InternalError = "INTERNAL_ERROR";
}

public sealed record SaveJobRequest(Guid CandidateProfileId, Guid JobPostingId);

public sealed record SaveJobResult(bool Success, bool AlreadySaved, string? ErrorCode = null, string? ErrorMessage = null)
{
    public static SaveJobResult Ok(bool alreadySaved) => new(true, alreadySaved);
    public static SaveJobResult Fail(string code, string message) => new(false, false, code, message);
}

public sealed record UnsaveJobRequest(Guid CandidateProfileId, Guid JobPostingId);

public sealed record UnsaveJobResult(bool Success, bool WasSaved, string? ErrorCode = null, string? ErrorMessage = null)
{
    public static UnsaveJobResult Ok(bool wasSaved) => new(true, wasSaved);
    public static UnsaveJobResult Fail(string code, string message) => new(false, false, code, message);
}

public sealed record SavedJobSummary(Guid CandidateProfileId, Guid JobPostingId, DateTime SavedAt);

public sealed record MySavedJobsResult(
    bool Success,
    IReadOnlyList<SavedJobSummary> Items,
    int TotalCount,
    string? NextCursor = null,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static MySavedJobsResult Ok(IReadOnlyList<SavedJobSummary> items, int totalCount, string? nextCursor = null) =>
        new(true, items, totalCount, nextCursor);
    public static MySavedJobsResult Fail(string code, string message) =>
        new(false, Array.Empty<SavedJobSummary>(), 0, null, code, message);
}
