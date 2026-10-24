using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.Add;

public interface IAbuseRateLimitPolicy
{
    Task<RateLimitCheckResult> CheckAndIncrementAsync(
        RateLimitCheckRequest request,
        CancellationToken ct = default);

    Task ResetCooldownAsync(
        AbuseRateLimitOperation operation,
        string actorKey,
        CancellationToken ct = default);
}
