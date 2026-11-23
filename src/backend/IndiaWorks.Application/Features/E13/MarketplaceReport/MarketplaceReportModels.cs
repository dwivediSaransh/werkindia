using System;

namespace IndiaWorks.Application.Features.E13.MarketplaceReport;

public static class MarketplaceReportErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string TargetNotFound = "TARGET_NOT_FOUND";
    public const string Forbidden = "FORBIDDEN";
    public const string ActionNotAllowed = "ACTION_NOT_ALLOWED";
}

public static class MarketplaceReportStatuses
{
    public const string Submitted = "SUBMITTED";
    public const string Open = "OPEN";
    public const string UnderReview = "UNDER_REVIEW";
    public const string Resolved = "RESOLVED";
    public const string Dismissed = "DISMISSED";
}

public sealed record MarketplaceReportRequest(
    string TargetType,
    string TargetId,
    string ReasonCode,
    string? Details = null,
    Guid? ReporterUserId = null);

public sealed record MarketplaceReportResult(
    bool Success,
    string ReportId,
    string Status,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static MarketplaceReportResult Ok(string reportId, string status) =>
        new(true, reportId, status);

    public static MarketplaceReportResult Fail(string errorCode, string errorMessage) =>
        new(false, string.Empty, string.Empty, errorCode, errorMessage);
}

public sealed record MarketplaceReportRecord(
    Guid Id,
    string TargetType,
    string TargetId,
    string ReasonCode,
    string? Details,
    string Status,
    DateTime CreatedAtUtc,
    Guid? ReporterUserId);
