using System;

namespace IndiaWorks.Application.Features.E13.Create;

/// <summary>
/// Read model for an audit entry produced by <see cref="AdminAuthorizationPolicyAndAuditWrapper"/>.
/// Exposes only actor, reason and correlation identifiers plus the action outcome;
/// no contact, credential or payment data is recorded.
/// </summary>
public sealed record AdminAuditRecord(
    Guid Id,
    DateTime OccurredAt,
    string Action,
    Guid ActorUserAccountId,
    Guid? OrganisationId,
    string? Reason,
    string? CorrelationId,
    string Outcome,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static AdminAuditRecord FailAttempt(
        string action,
        Guid actorUserAccountId,
        Guid? organisationId,
        string? reason,
        string? correlationId,
        string outcome,
        string? errorCode,
        string? errorMessage) =>
        new(Guid.NewGuid(), DateTime.UtcNow, action, actorUserAccountId, organisationId, reason, correlationId, outcome, errorCode, errorMessage);

    public static AdminAuditRecord SuccessAttempt(
        string action,
        Guid actorUserAccountId,
        Guid? organisationId,
        string? reason,
        string? correlationId) =>
        new(Guid.NewGuid(), DateTime.UtcNow, action, actorUserAccountId, organisationId, reason, correlationId, "Success", null, null);
}
