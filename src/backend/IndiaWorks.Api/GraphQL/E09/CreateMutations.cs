using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E09.Types;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E09.Implement;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E09;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class NotificationMutations
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public NotificationMutations(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    [GraphQLDescription("Marks an in-app notification as read.")]
    public async Task<MarkNotificationReadPayload> MarkNotificationRead(
        MarkNotificationReadInput input,
        [Service] UnifiedNotificationDeliveryService deliveryService = null!,
        [Service] IOrganisationMembershipRepository membershipRepo = null!,
        CancellationToken cancellationToken = default)
    {
        if (input.NotificationId == Guid.Empty)
        {
            return MarkNotificationReadPayload.Fail("VALIDATION_FAILED", "NotificationId must not be empty.");
        }

        // Authorize organisation access if organisationId is provided
        if (input.OrganisationId.HasValue && input.OrganisationId.Value != Guid.Empty)
        {
            var callerUserId = ResolveCallerUserId();
            if (callerUserId != Guid.Empty && membershipRepo != null)
            {
                var membership = await membershipRepo.GetAsync(input.OrganisationId.Value, callerUserId, cancellationToken);
                if (membership == null)
                {
                    return MarkNotificationReadPayload.Fail("FORBIDDEN", "Caller is not authorized to update organisation notification state.");
                }
            }
        }

        var success = await deliveryService.MarkNotificationReadAsync(input.NotificationId, cancellationToken);
        if (!success)
        {
            return MarkNotificationReadPayload.Fail("NOT_FOUND", "Notification record not found or could not be updated.", input.NotificationId);
        }

        return MarkNotificationReadPayload.Ok(input.NotificationId);
    }

    private Guid ResolveCallerUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user != null)
        {
            var sub = user.FindFirstValue(ClaimTypes.NameIdentifier) ??
                      user.FindFirstValue("sub");
            if (Guid.TryParse(sub, out var guid) && guid != Guid.Empty)
            {
                return guid;
            }
        }
        return Guid.Empty;
    }
}
