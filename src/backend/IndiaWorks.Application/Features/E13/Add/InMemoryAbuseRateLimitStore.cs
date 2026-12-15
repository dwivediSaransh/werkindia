using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.Add;

public sealed class InMemoryAbuseRateLimitStore : IAbuseRateLimitStore
{
    private readonly ConcurrentDictionary<string, List<DateTimeOffset>> _buckets = new();
    private readonly object _syncRoot = new();

    public Task<(int currentCount, int retryAfterSeconds)> IncrementAndCheckAsync(
        string key,
        int windowSeconds,
        int limit,
        CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var windowStart = now.AddSeconds(-windowSeconds);

        lock (_syncRoot)
        {
            var timestamps = _buckets.GetOrAdd(key, _ => new List<DateTimeOffset>());

            // Purge expired entries
            timestamps.RemoveAll(ts => ts < windowStart);

            if (timestamps.Count >= limit)
            {
                // Calculate time until the oldest record exits the window
                var oldest = timestamps[0];
                var retryAfter = (int)Math.Max(1, Math.Ceiling((oldest.AddSeconds(windowSeconds) - now).TotalSeconds));
                return Task.FromResult((timestamps.Count, retryAfter));
            }

            timestamps.Add(now);
            return Task.FromResult((timestamps.Count, 0));
        }
    }

    public Task ResetAsync(string key, CancellationToken ct = default)
    {
        lock (_syncRoot)
        {
            _buckets.TryRemove(key, out _);
        }
        return Task.CompletedTask;
    }
}
