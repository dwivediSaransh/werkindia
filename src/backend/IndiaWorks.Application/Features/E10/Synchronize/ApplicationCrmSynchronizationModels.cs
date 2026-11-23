using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Synchronize;

public static class ApplicationCrmSyncErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string JobNotOpen = "JOB_NOT_OPEN";
    public const string HardRequirementMissing = "HARD_REQUIREMENT_MISSING";
    public const string AlreadyApplied = "ALREADY_APPLIED";
}

public sealed record SynchronizeShortlistRequest(
    Guid OrganisationId,
    Guid ApplicationId,
    Guid CallerUserId,
    string? Notes = null);

public sealed record SynchronizeContactRequest(
    Guid OrganisationId,
    Guid ApplicationId,
    Guid CallerUserId,
    string Channel,
    string? Details = null);

public sealed record SynchronizeInterviewRequest(
    Guid OrganisationId,
    Guid ApplicationId,
    Guid CallerUserId,
    Guid InterviewId,
    string InterviewType,
    DateTime ScheduledStartAt,
    string? Notes = null);

public sealed record SynchronizeOfferRequest(
    Guid OrganisationId,
    Guid ApplicationId,
    Guid CallerUserId,
    Guid OfferId,
    string? Notes = null);

public sealed record SynchronizeHireRequest(
    Guid OrganisationId,
    Guid ApplicationId,
    Guid CallerUserId,
    string? Notes = null);

public sealed record SynchronizeRejectRequest(
    Guid OrganisationId,
    Guid ApplicationId,
    Guid CallerUserId,
    string? Reason = null);

public sealed record ApplicationCrmSyncResult(
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    Guid? ApplicationId,
    ApplicationStatus? ApplicationStatus,
    string? RelationshipStage,
    int TotalEventsCount)
{
    public static ApplicationCrmSyncResult Ok(
        Guid applicationId,
        ApplicationStatus applicationStatus,
        string relationshipStage,
        int totalEventsCount) =>
        new(true, null, null, applicationId, applicationStatus, relationshipStage, totalEventsCount);

    public static ApplicationCrmSyncResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, null, null, null, 0);
}
