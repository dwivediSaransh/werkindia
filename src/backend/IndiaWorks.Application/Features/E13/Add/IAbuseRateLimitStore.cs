using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.Add;

public interface IAbuseRateLimitStore
{
    Task<(int currentCount, int retryAfterSeconds)> IncrementAndCheckAsync(
        string key,
        int windowSeconds,
        int limit,
        CancellationToken ct = default);

    Task ResetAsync(string key, CancellationToken ct = default);
}
