using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E15.Implement;

/// <summary>
/// Contract for retrieving application secrets securely from environment variables,
/// secret stores, or cloud key vaults without exposing raw secret material in application logs.
/// </summary>
public interface ISecretProvider
{
    /// <summary>
    /// Retrieves the secret value for the specified key, or null if not found.
    /// </summary>
    Task<string?> GetSecretAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves the secret value for the specified key, or throws a <see cref="SecretNotFoundException"/> if not configured.
    /// </summary>
    Task<string> GetRequiredSecretAsync(string key, CancellationToken cancellationToken = default);
}

public sealed class SecretNotFoundException : System.Exception
{
    public const string StableErrorCode = "SECRET_NOT_FOUND";

    public string Key { get; }
    public string ErrorCode => StableErrorCode;

    public SecretNotFoundException(string key)
        : base($"Secret key '{key}' was not found in the configured secret provider.")
    {
        Key = key;
    }
}
