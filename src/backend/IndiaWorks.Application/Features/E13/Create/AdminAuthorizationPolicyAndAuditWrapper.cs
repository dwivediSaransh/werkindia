using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E13.Create;

/// <summary>
/// Admin authorization policy and audit wrapper (IW8-248).
/// ADMIN persona only; every privileged action records actor/reason/correlation.
/// </summary>
public sealed class AdminAuthorizationPolicyAndAuditWrapper
{
    private readonly IAdminAuthorizationPolicy _policy;
    private readonly IAdminAuditStore _auditStore;
    private readonly ILogger<AdminAuthorizationPolicyAndAuditWrapper> _logger;

    public AdminAuthorizationPolicyAndAuditWrapper(
        IAdminAuthorizationPolicy policy,
        IAdminAuditStore auditStore,
        ILogger<AdminAuthorizationPolicyAndAuditWrapper> logger)
    {
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));
        _auditStore = auditStore ?? throw new ArgumentNullException(nameof(auditStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<AdminAuthorizationPolicyAndAuditWrapperResult> HandleAsync(
        AdminAuthorizationPolicyAndAuditWrapperRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate request boundary invariants before any protected data access.
        if (request.CallerUserAccountId == Guid.Empty)
        {
            _logger.LogWarning("Privileged action rejected: CallerUserAccountId is empty.");
            return AdminAuthorizationPolicyAndAuditWrapperResult.Fail(
                null,
                "VALIDATION_FAILED",
                "CallerUserAccountId must not be empty.");
        }

        if (request.OrganisationId is null || request.OrganisationId == Guid.Empty)
        {
            _logger.LogWarning("Privileged action rejected: OrganisationId is empty.");
            return AdminAuthorizationPolicyAndAuditWrapperResult.Fail(
                null,
                "VALIDATION_FAILED",
                "OrganisationId must not be empty for org-scoped privileged actions.");
        }

        if (request.Reason is not null && string.IsNullOrWhiteSpace(request.Reason))
        {
            _logger.LogWarning("Privileged action rejected: Reason is empty when supplied.");
            return AdminAuthorizationPolicyAndAuditWrapperResult.Fail(
                null,
                "VALIDATION_FAILED",
                "Reason must not be empty when supplied.");
        }

        if (request.CorrelationId is not null &&
            (request.CorrelationId.Length > MaxCorrelationIdLength || !IsValidCorrelationId(request.CorrelationId)))
        {
            _logger.LogWarning("Privileged action rejected: CorrelationId is not acceptable.");
            return AdminAuthorizationPolicyAndAuditWrapperResult.Fail(
                null,
                "VALIDATION_FAILED",
                "CorrelationId must be at most 200 characters and contain no control characters.");
        }

        // 2. Authorize ownership/organisation role before business mutation.
        var authorization = await _policy.AuthorizeAsync(
            new AdminAuthorizationContext(request.CallerUserAccountId, request.OrganisationId, request.CorrelationId),
            cancellationToken);

        // 3. Execute the privileged action and record the outcome with actor/reason/correlation.
        var audit = AdminAuditRecord.SuccessAttempt(
            action: GetActionName(request.Action),
            actorUserAccountId: request.CallerUserAccountId,
            organisationId: request.OrganisationId.Value,
            reason: request.Reason,
            correlationId: request.CorrelationId);

        if (!authorization.IsAuthorized)
        {
            audit = AdminAuditRecord.FailAttempt(
                action: GetActionName(request.Action),
                actorUserAccountId: request.CallerUserAccountId,
                organisationId: request.OrganisationId.Value,
                reason: request.Reason,
                correlationId: request.CorrelationId,
                outcome: "Failure",
                errorCode: authorization.ErrorCode,
                errorMessage: authorization.Reason);

            await _auditStore.RecordAsync(audit, cancellationToken);
            _logger.LogWarning(
                "Admin privileged action {Action} denied for organisation {OrganisationId} by user {CallerUserAccountId}: {ErrorCode} {ErrorMessage}",
                GetActionName(request.Action),
                MaskGuid(request.OrganisationId.Value),
                MaskUserId(request.CallerUserAccountId),
                authorization.ErrorCode,
                authorization.Reason);

            return AdminAuthorizationPolicyAndAuditWrapperResult.Fail(
                audit,
                authorization.ErrorCode,
                authorization.Reason);
        }

        try
        {
            await request.Action.ExecuteAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            audit = audit with
            {
                Outcome = "Failure",
                ErrorCode = "EXECUTION_FAILED",
                ErrorMessage = MaskException(ex)
            };

            await _auditStore.RecordAsync(audit, cancellationToken);
            _logger.LogWarning(
                "Admin privileged action {Action} failed for organisation {OrganisationId} by user {CallerUserAccountId}: {ErrorCode}",
                GetActionName(request.Action),
                MaskGuid(request.OrganisationId.Value),
                MaskUserId(request.CallerUserAccountId),
                "EXECUTION_FAILED");

            return AdminAuthorizationPolicyAndAuditWrapperResult.Fail(
                audit,
                "EXECUTION_FAILED",
                "Privileged action failed.");
        }

        await _auditStore.RecordAsync(audit, cancellationToken);
        _logger.LogInformation(
            "Admin privileged action {Action} executed for organisation {OrganisationId} by user {CallerUserAccountId} outcome {Outcome} correlation {CorrelationId}",
            GetActionName(request.Action),
            MaskGuid(request.OrganisationId.Value),
            MaskUserId(request.CallerUserAccountId),
            audit.Outcome,
            request.CorrelationId ?? "");

        return AdminAuthorizationPolicyAndAuditWrapperResult.Ok(audit, request.CallerUserAccountId, request.OrganisationId.Value);
    }

    private static string GetActionName(IAdminPrivilegedAction action) =>
        action.GetType().Name;

    private static bool IsValidCorrelationId(string correlationId) =>
        !correlationId.Any(ch => char.IsControl(ch));

    private static string MaskException(Exception ex) =>
        $"Exception: {ex.GetType().Name}";

    private static string MaskGuid(Guid guid) =>
        guid.ToString("N")[..8];

    private static string MaskUserId(Guid userId) =>
        userId.ToString("N")[..8] + "…";

    private const int MaxCorrelationIdLength = 200;
}
