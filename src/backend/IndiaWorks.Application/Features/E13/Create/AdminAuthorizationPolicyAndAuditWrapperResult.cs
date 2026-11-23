using System;

namespace IndiaWorks.Application.Features.E13.Create;

/// <summary>
/// Result of executing a privileged admin action through the wrapper.
/// </summary>
public sealed record AdminAuthorizationPolicyAndAuditWrapperResult(
    bool IsSuccess,
    AdminAuditRecord? Audit,
    Guid? ActorUserAccountId,
    Guid? OrganisationId,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static AdminAuthorizationPolicyAndAuditWrapperResult Ok(AdminAuditRecord audit, Guid? actorUserAccountId, Guid? organisationId) =>
        new(true, audit, actorUserAccountId, organisationId, null, null);

    public static AdminAuthorizationPolicyAndAuditWrapperResult Fail(AdminAuditRecord? audit, string? errorCode, string? errorMessage) =>
        new(false, audit, null, null, errorCode, errorMessage);
}
