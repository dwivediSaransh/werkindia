using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E15.Implement;

/// <summary>
/// Default implementation of <see cref="ISecretProvider"/> that loads secrets from
/// environment variables, Azure/AWS secret providers mapped into <see cref="IConfiguration"/>,
/// with safe logging (never logging secret values).
/// </summary>
public sealed class EnvironmentSecretProvider : ISecretProvider
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EnvironmentSecretProvider> _logger;
    private readonly ConcurrentDictionary<string, string?> _cache = new(StringComparer.OrdinalIgnoreCase);

    public EnvironmentSecretProvider(
        IConfiguration configuration,
        ILogger<EnvironmentSecretProvider> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public Task<string?> GetSecretAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return Task.FromResult<string?>(null);
        }

        if (_cache.TryGetValue(key, out var cached))
        {
            return Task.FromResult(cached);
        }

        // Try direct IConfiguration
        var value = _configuration[key];

        // Try normalized environment variable (replace ':' with '__')
        if (string.IsNullOrEmpty(value))
        {
            var envKey = key.Replace(':', '_').Replace('.', '_');
            value = Environment.GetEnvironmentVariable(envKey)
                ?? Environment.GetEnvironmentVariable(key);
        }

        _cache[key] = value;

        if (string.IsNullOrEmpty(value))
        {
            _logger.LogDebug("Secret key '{SecretKey}' was requested but not found in provider.", key);
        }
        else
        {
            _logger.LogDebug("Secret key '{SecretKey}' successfully resolved from secret provider.", key);
        }

        return Task.FromResult(value);
    }

    public async Task<string> GetRequiredSecretAsync(string key, CancellationToken cancellationToken = default)
    {
        var secret = await GetSecretAsync(key, cancellationToken);
        if (string.IsNullOrWhiteSpace(secret))
        {
            _logger.LogWarning("Required secret key '{SecretKey}' is missing or empty.", key);
            throw new SecretNotFoundException(key);
        }

        return secret;
    }
}
