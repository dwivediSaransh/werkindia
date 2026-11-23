using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Application.Features.E09.Implement;

public static class AlertErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string ChannelNotOptedIn = "CHANNEL_NOT_OPTED_IN";
    public const string DeliveryAlreadyExists = "DELIVERY_ALREADY_EXISTS";
    public const string ProviderFailure = "PROVIDER_FAILURE";
    public const string InternalError = "INTERNAL_ERROR";
}

public sealed record SaveJobSearchRequest(
    Guid CandidateProfileId,
    string FilterJson,
    string? Name = null,
    string? SortCode = null,
    bool IsDefault = false,
    Guid? Id = null);

public sealed record SaveJobSearchResult(
    bool Success,
    SavedJobSearch? Item = null,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static SaveJobSearchResult Ok(SavedJobSearch item) => new(true, item);
    public static SaveJobSearchResult Fail(string code, string message) => new(false, null, code, message);
}

public sealed record CreateJobAlertRequest(
    Guid CandidateProfileId,
    string Channel,
    string Frequency,
    bool ExplicitChannelOptIn,
    Guid? SavedJobSearchId = null,
    string? Name = null,
    string? FilterJson = null,
    string? Timezone = "Asia/Kolkata",
    string? QuietHoursStart = null,
    string? QuietHoursEnd = null);

public sealed record UpdateJobAlertRequest(
    Guid Id,
    Guid CandidateProfileId,
    string Channel,
    string Frequency,
    bool ExplicitChannelOptIn,
    string? Name = null,
    string? Timezone = null,
    string? QuietHoursStart = null,
    string? QuietHoursEnd = null);

public sealed record JobAlertResult(
    bool Success,
    JobAlertSubscription? Item = null,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static JobAlertResult Ok(JobAlertSubscription item) => new(true, item);
    public static JobAlertResult Fail(string code, string message) => new(false, null, code, message);
}

public sealed record JobAlertDeliveriesResult(
    bool Success,
    IReadOnlyList<JobAlertDelivery> Items,
    int TotalCount,
    string? NextCursor,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static JobAlertDeliveriesResult Ok(IReadOnlyList<JobAlertDelivery> items, int totalCount, string? nextCursor) =>
        new(true, items, totalCount, nextCursor);
    public static JobAlertDeliveriesResult Fail(string code, string message) =>
        new(false, Array.Empty<JobAlertDelivery>(), 0, null, code, message);
}
