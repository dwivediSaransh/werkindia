using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E13.Add;

/// <summary>
/// Central abuse and rate-limit policy for OTP, apply, contact, report, and unlock (IW8-260).
/// Enforces operation-specific counters, sliding windows, and cooldown periods.
/// Emits structured security telemetry on throttling with masked identifiers.
/// </summary>
public sealed class AbuseRateLimitPolicy : IAbuseRateLimitPolicy
{
    private readonly IAbuseRateLimitStore _store;
    private readonly ILogger<AbuseRateLimitPolicy> _logger;

    public AbuseRateLimitPolicy(
        IAbuseRateLimitStore store,
        ILogger<AbuseRateLimitPolicy> logger)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<RateLimitCheckResult> CheckAndIncrementAsync(
        RateLimitCheckRequest request,
        CancellationToken ct = default)
    {
        if (request is null)
        {
            return RateLimitCheckResult.ValidationFail("Request cannot be null.");
        }

        if (string.IsNullOrWhiteSpace(request.ActorKey))
        {
            _logger.LogWarning("Abuse check rejected: ActorKey is empty for operation {Operation}.", request.Operation);
            return RateLimitCheckResult.ValidationFail("ActorKey must not be empty.");
        }

        var (limit, windowSeconds, errorCode) = GetPolicyConfig(request.Operation);
        var bucketKey = $"{request.Operation}:{request.ActorKey.Trim().ToLowerInvariant()}";

        var (currentCount, retryAfter) = await _store.IncrementAndCheckAsync(
            bucketKey, windowSeconds, limit, ct);

        if (retryAfter > 0)
        {
            _logger.LogWarning(
                "Rate limit exceeded: operation {Operation} by actor {Actor} current {Count} limit {Limit} retryAfter {RetryAfter}s",
                request.Operation,
                MaskActorKey(request.ActorKey),
                currentCount,
                limit,
                retryAfter);

            return RateLimitCheckResult.Throttled(
                errorCode: errorCode,
                message: $"Rate limit exceeded for {request.Operation}. Please retry after {retryAfter} seconds.",
                retryAfterSeconds: retryAfter,
                currentCount: currentCount,
                limit: limit,
                windowSeconds: windowSeconds);
        }

        _logger.LogDebug(
            "Rate limit check passed: operation {Operation} by actor {Actor} count {Count}/{Limit}",
            request.Operation,
            MaskActorKey(request.ActorKey),
            currentCount,
            limit);

        return RateLimitCheckResult.Allowed(currentCount, limit, windowSeconds);
    }

    public Task ResetCooldownAsync(
        AbuseRateLimitOperation operation,
        string actorKey,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(actorKey))
        {
            return Task.CompletedTask;
        }

        var bucketKey = $"{operation}:{actorKey.Trim().ToLowerInvariant()}";
        return _store.ResetAsync(bucketKey, ct);
    }

    private static (int Limit, int WindowSeconds, string ErrorCode) GetPolicyConfig(AbuseRateLimitOperation operation) =>
        operation switch
        {
            AbuseRateLimitOperation.OtpSend => (5, 900, AbuseRateLimitErrorCodes.RateLimited),
            AbuseRateLimitOperation.OtpVerify => (5, 300, AbuseRateLimitErrorCodes.OtpAttemptsExceeded),
            AbuseRateLimitOperation.JobApply => (30, 3600, AbuseRateLimitErrorCodes.RateLimited),
            AbuseRateLimitOperation.ContactReveal => (50, 3600, AbuseRateLimitErrorCodes.RateLimited),
            AbuseRateLimitOperation.MarketplaceReport => (10, 3600, AbuseRateLimitErrorCodes.RateLimited),
            AbuseRateLimitOperation.BlockCandidate => (30, 3600, AbuseRateLimitErrorCodes.RateLimited),
            AbuseRateLimitOperation.CandidateUnlock => (20, 3600, AbuseRateLimitErrorCodes.RateLimited),
            _ => (10, 60, AbuseRateLimitErrorCodes.RateLimited)
        };

    private static string MaskActorKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return "empty";
        if (key.Length <= 4) return "****";
        return key[..2] + "****" + key[^2..];
    }
}
