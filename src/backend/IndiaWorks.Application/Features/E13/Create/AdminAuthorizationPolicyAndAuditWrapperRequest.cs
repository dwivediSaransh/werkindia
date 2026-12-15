using System;

namespace IndiaWorks.Application.Features.E13.Create;

/// <summary>
/// Request through the admin authorization policy and audit wrapper.
/// ADMIN persona only; every privileged action records actor/reason/correlation.
/// </summary>
public sealed record AdminAuthorizationPolicyAndAuditWrapperRequest(
    Guid CallerUserAccountId,
    Guid? OrganisationId,
    string? Reason,
    string? CorrelationId,
    IAdminPrivilegedAction Action);
