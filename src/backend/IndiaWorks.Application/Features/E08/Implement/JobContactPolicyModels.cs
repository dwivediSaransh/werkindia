using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Application.Features.E08.Implement;

public static class ContactPolicyErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string JobNotOpen = "JOB_NOT_OPEN";
    public const string CandidateNotFound = "CANDIDATE_NOT_FOUND";
    public const string ContactNotAvailable = "CONTACT_NOT_AVAILABLE";
    public const string OutsideContactWindow = "OUTSIDE_CONTACT_WINDOW";
    public const string ApplicationRequired = "APPLICATION_REQUIRED";
    public const string ContactBlocked = "CONTACT_BLOCKED";
    public const string ChannelDisabled = "CHANNEL_DISABLED";
}

public sealed record ContactAvailabilityRequest(
    Guid CandidateProfileId,
    Guid JobPostingId,
    ContactChannel Channel,
    TimeOnly? CurrentTime = null,
    DayOfWeek? CurrentDay = null,
    bool IsCandidateBlocked = false,
    bool IsEmployerBlocked = false);

public sealed record ContactAvailabilityResult(
    bool IsAllowed,
    ContactChannel RequestedChannel,
    IReadOnlyList<ContactChannel> AllowedChannels,
    bool RequiresApplication,
    bool HasApplication,
    TimeOnly? WindowStartTime,
    TimeOnly? WindowEndTime,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static ContactAvailabilityResult Allowed(
        ContactChannel channel,
        IReadOnlyList<ContactChannel> allowedChannels,
        bool requiresApplication,
        bool hasApplication,
        TimeOnly? windowStartTime = null,
        TimeOnly? windowEndTime = null) =>
        new(true, channel, allowedChannels, requiresApplication, hasApplication, windowStartTime, windowEndTime);

    public static ContactAvailabilityResult Denied(
        ContactChannel channel,
        string errorCode,
        string errorMessage,
        IReadOnlyList<ContactChannel>? allowedChannels = null,
        bool requiresApplication = false,
        bool hasApplication = false,
        TimeOnly? windowStartTime = null,
        TimeOnly? windowEndTime = null) =>
        new(false, channel, allowedChannels ?? Array.Empty<ContactChannel>(), requiresApplication, hasApplication, windowStartTime, windowEndTime, errorCode, errorMessage);
}
