using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Domain.E02;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E13.Create;

/// <summary>
/// Enforces ADMIN persona only for org-scoped privileged actions.
/// The policy checks the caller's membership in the target organisation; the
/// caller persona is validated by the authentication transport.
/// </summary>
public sealed class AdminAuthorizationPolicy : IAdminAuthorizationPolicy
{
    private readonly IOrganisationMembershipRepository _membershipRepository;
    private readonly ILogger<AdminAuthorizationPolicy> _logger;

    public AdminAuthorizationPolicy(
        IOrganisationMembershipRepository membershipRepository,
        ILogger<AdminAuthorizationPolicy> logger)
    {
        _membershipRepository = membershipRepository ?? throw new ArgumentNullException(nameof(membershipRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<AdminAuthorizationPolicyResult> AuthorizeAsync(
        AdminAuthorizationContext context,
        CancellationToken cancellationToken = default)
    {
        if (context.CallerUserAccountId == Guid.Empty)
        {
            _logger.LogWarning("Admin authorization rejected: CallerUserAccountId is empty.");
            return AdminAuthorizationPolicyResult.Fail("VALIDATION_FAILED", "CallerUserAccountId must not be empty.");
        }

        if (context.OrganisationId is null || context.OrganisationId == Guid.Empty)
        {
            _logger.LogWarning("Admin authorization rejected: OrganisationId is empty.");
            return AdminAuthorizationPolicyResult.Fail("VALIDATION_FAILED", "OrganisationId must not be empty for org-scoped privileged actions.");
        }

        var membership = await _membershipRepository.GetAsync(
            context.OrganisationId.Value,
            context.CallerUserAccountId,
            cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            _logger.LogWarning(
                "Admin authorization rejected: no active membership for organisation {OrganisationId} by user {CallerUserAccountId}.",
                context.OrganisationId.Value,
                MaskUserId(context.CallerUserAccountId));

            return AdminAuthorizationPolicyResult.Fail(
                "FORBIDDEN",
                "ADMIN persona required: active Owner or Admin membership is required.");
        }

        if (!membership.CanManageTeam())
        {
            _logger.LogWarning(
                "Admin authorization rejected: caller {CallerUserAccountId} lacks Owner/Admin role in organisation {OrganisationId}.",
                MaskUserId(context.CallerUserAccountId),
                context.OrganisationId.Value);

            return AdminAuthorizationPolicyResult.Fail(
                "ROLE_NOT_ALLOWED",
                "ADMIN persona required: Owner or Admin role is required.");
        }

        return AdminAuthorizationPolicyResult.Ok($"Admin authorized for organisation {context.OrganisationId.Value}.");
    }

    private static string MaskUserId(Guid userId) =>
        userId.ToString("N")[..8] + "…";
}
