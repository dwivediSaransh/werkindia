using System;

namespace IndiaWorks.Application.Features.E13.Add;

public enum AbuseRateLimitOperation
{
    OtpSend,
    OtpVerify,
    JobApply,
    ContactReveal,
    MarketplaceReport,
    CandidateUnlock,
    BlockCandidate
}

public sealed record RateLimitCheckRequest(
    AbuseRateLimitOperation Operation,
    string ActorKey,
    string? IpAddress = null,
    string? CorrelationId = null);

public sealed record RateLimitCheckResult
{
    public bool IsAllowed { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
    public int? RetryAfterSeconds { get; init; }
    public int CurrentCount { get; init; }
    public int Limit { get; init; }
    public int WindowSeconds { get; init; }

    public static RateLimitCheckResult Allowed(int currentCount, int limit, int windowSeconds) =>
        new()
        {
            IsAllowed = true,
            CurrentCount = currentCount,
            Limit = limit,
            WindowSeconds = windowSeconds
        };

    public static RateLimitCheckResult Throttled(
        string errorCode,
        string message,
        int retryAfterSeconds,
        int currentCount,
        int limit,
        int windowSeconds) =>
        new()
        {
            IsAllowed = false,
            ErrorCode = errorCode,
            ErrorMessage = message,
            RetryAfterSeconds = retryAfterSeconds,
            CurrentCount = currentCount,
            Limit = limit,
            WindowSeconds = windowSeconds
        };

    public static RateLimitCheckResult ValidationFail(string message) =>
        new()
        {
            IsAllowed = false,
            ErrorCode = AbuseRateLimitErrorCodes.ValidationFailed,
            ErrorMessage = message,
            CurrentCount = 0,
            Limit = 0,
            WindowSeconds = 0
        };
}
