using System;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E13.Create;

/// <summary>
/// Authorization policy: a signed Admin persona and operator-managed platform provisioning are required.
/// Tenant Owner/Admin membership does not confer platform administration.
/// </summary>
public interface IAdminAuthorizationPolicy
{
    /// <summary>
    /// Authorizes the caller for an org-scoped privileged action.
    /// </summary>
    Task<AdminAuthorizationPolicyResult> AuthorizeAsync(
        AdminAuthorizationContext context,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Context carried by <see cref="IAdminAuthorizationPolicy"/>.
/// </summary>
public sealed record AdminAuthorizationContext(
    Guid CallerUserAccountId,
    Guid? OrganisationId,
    string? CorrelationId);

/// <summary>
/// Stable machine-readable result of an authorization attempt.
/// </summary>
public sealed record AdminAuthorizationPolicyResult(
    bool IsAuthorized,
    string? Reason,
    string? ErrorCode)
{
    public static AdminAuthorizationPolicyResult Ok(string reason) =>
        new(true, reason, null);

    public static AdminAuthorizationPolicyResult Fail(string errorCode, string reason) =>
        new(false, reason, errorCode);
}
