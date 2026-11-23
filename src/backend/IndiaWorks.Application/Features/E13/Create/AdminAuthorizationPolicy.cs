using IndiaWorks.Application.Features.E01.Implement;
using IndiaWorks.Application.Features.E02.Implement;
using Microsoft.Extensions.Logging;
namespace IndiaWorks.Application.Features.E13.Create;
/// <summary>Platform privilege requires an active signed Admin session and explicit operator provisioning.</summary>
public sealed class AdminAuthorizationPolicy(ILogger<AdminAuthorizationPolicy> logger, IPlatformAdminAccess? administrators = null) : IAdminAuthorizationPolicy
{
    public Task<AdminAuthorizationPolicyResult> AuthorizeAsync(AdminAuthorizationContext context, CancellationToken cancellationToken = default)
    {
        if (context.CallerUserAccountId == Guid.Empty || context.OrganisationId is null || context.OrganisationId == Guid.Empty)
            return Task.FromResult(AdminAuthorizationPolicyResult.Fail("VALIDATION_FAILED", "Actor and target organisation are required."));
        logger.LogDebug("Checking trusted platform administrator context.");
        return Task.FromResult(administrators?.IsActive(context.CallerUserAccountId) == true
            ? AdminAuthorizationPolicyResult.Ok("Platform administrator authorized.")
            : AdminAuthorizationPolicyResult.Fail("FORBIDDEN", "An active provisioned Admin session is required."));
    }
}
