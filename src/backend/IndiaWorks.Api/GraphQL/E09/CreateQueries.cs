using System;
using System.Collections.Generic;
using System.Linq;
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

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class NotificationQueries
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public NotificationQueries(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    [GraphQLDescription("Queries in-app notifications with candidate/employer segregation and unread filter.")]
    public async Task<IReadOnlyList<InAppNotificationType>> InAppNotifications(
        Guid? candidateProfileId,
        Guid? organisationId,
        bool unreadOnly = false,
        [Service] UnifiedNotificationDeliveryService deliveryService = null!,
        [Service] IOrganisationMembershipRepository membershipRepo = null!,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId.HasValue && candidateProfileId.Value == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetCode("VALIDATION_FAILED")
                .SetMessage("CandidateProfileId must not be empty.")
                .Build());
        }

        if (organisationId.HasValue && organisationId.Value == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetCode("VALIDATION_FAILED")
                .SetMessage("OrganisationId must not be empty.")
                .Build());
        }

        if (!candidateProfileId.HasValue && !organisationId.HasValue)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetCode("VALIDATION_FAILED")
                .SetMessage("Either candidateProfileId or organisationId must be provided.")
                .Build());
        }

        // Authorize organisation access if organisationId is provided
        if (organisationId.HasValue)
        {
            var callerUserId = ResolveCallerUserId();
            if (callerUserId != Guid.Empty && membershipRepo != null)
            {
                var membership = await membershipRepo.GetAsync(organisationId.Value, callerUserId, cancellationToken);
                if (membership == null)
                {
                    throw new GraphQLException(ErrorBuilder.New()
                        .SetCode("FORBIDDEN")
                        .SetMessage("Caller is not authorized to access organisation notifications.")
                        .Build());
                }
            }
        }

        IReadOnlyList<InAppNotificationDto> dtos;
        if (organisationId.HasValue)
        {
            dtos = await deliveryService.GetInAppNotificationsForOrganisationAsync(organisationId.Value, unreadOnly, cancellationToken);
        }
        else
        {
            dtos = await deliveryService.GetInAppNotificationsForCandidateAsync(candidateProfileId!.Value, unreadOnly, cancellationToken);
        }

        return dtos.Select(d => new InAppNotificationType
        {
            Id = d.Id,
            NotificationPreferenceId = d.NotificationPreferenceId,
            Title = d.Title,
            Body = d.Body,
            Purpose = d.Purpose,
            Channel = d.Channel,
            Status = d.Status,
            IsRead = d.IsRead,
            CreatedAt = d.CreatedAt,
            ReadAt = d.ReadAt
        }).ToList();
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
