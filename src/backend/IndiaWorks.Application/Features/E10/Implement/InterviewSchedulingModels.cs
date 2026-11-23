using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

public static class InterviewSchedulingErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
}

public sealed record ScheduleInterviewRequest(
    Guid OrganisationId,
    Guid ApplicationId,
    Guid ScheduledByUserAccountId,
    string InterviewType,
    DateTime StartAt,
    DateTime? EndAt = null,
    string? Timezone = null,
    string? LocationText = null,
    byte[]? MeetingUrlEncrypted = null,
    string? Notes = null);

public sealed record RescheduleInterviewRequest(
    Guid OrganisationId,
    Guid InterviewId,
    Guid CallerUserId,
    DateTime NewStartAt,
    DateTime? NewEndAt = null,
    string? Timezone = null,
    string? LocationText = null,
    string? Notes = null);

public sealed record CancelInterviewRequest(
    Guid OrganisationId,
    Guid InterviewId,
    Guid CallerUserId,
    string? Reason = null);

public sealed record CompleteInterviewRequest(
    Guid OrganisationId,
    Guid InterviewId,
    Guid CallerUserId,
    string? Outcome = null,
    string? Notes = null);

public sealed record InterviewDto(
    Guid Id,
    Guid ApplicationId,
    Guid OrganisationId,
    Guid ScheduledByUserAccountId,
    string InterviewType,
    DateTime ScheduledStartAt,
    DateTime? ScheduledEndAt,
    string? TimeZoneId,
    string? LocationText,
    string Status,
    string? Outcome,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static InterviewDto FromDomain(Interview interview) =>
        new(
            interview.Id,
            interview.CandidateApplicationId,
            interview.OrganisationId,
            interview.ScheduledByUserAccountId,
            interview.InterviewType,
            interview.ScheduledStartAt,
            interview.ScheduledEndAt,
            interview.TimeZoneId,
            interview.LocationText,
            interview.Status,
            interview.Outcome,
            interview.Notes,
            interview.CreatedAt,
            interview.UpdatedAt);
}

public sealed record InterviewSchedulingResult(
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    InterviewDto? Interview)
{
    public static InterviewSchedulingResult Ok(InterviewDto interview) =>
        new(true, null, null, interview);

    public static InterviewSchedulingResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, null);
}

public sealed record InterviewListResult(
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    IReadOnlyList<InterviewDto> Interviews)
{
    public static InterviewListResult Ok(IReadOnlyList<InterviewDto> interviews) =>
        new(true, null, null, interviews);

    public static InterviewListResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, Array.Empty<InterviewDto>());
}
