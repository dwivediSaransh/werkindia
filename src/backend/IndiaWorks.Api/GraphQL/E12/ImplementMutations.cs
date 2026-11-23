using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E12.Types;
using IndiaWorks.Application.Features.E12.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E12;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class ImplementMutations
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ImplementMutations(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<JobPromotionType> PromoteJob(
        PromotionPurchaseActivationInput input,
        [Service] PromotionPurchaseActivationService promotionService,
        CancellationToken ct = default)
    {
        // Resolve authenticated actor/context
        var callerUserId = ResolveCallerUserId(input.CallerUserId);
        if (callerUserId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Unauthenticated or missing caller user account identifier.")
                .SetCode("FORBIDDEN")
                .Build());
        }

        // Validate input
        if (input.OrganisationId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("OrganisationId must not be empty.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        if (input.JobPostingId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("JobPostingId must not be empty.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        if (input.PromotionProductId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("PromotionProductId must not be empty.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var effectiveStartDate = input.StartDateUtc ?? input.StartsAt;

        var request = new PromotionPurchaseActivationRequest(
            OrganisationId: input.OrganisationId,
            JobPostingId: input.JobPostingId,
            PromotionProductId: input.PromotionProductId,
            CallerUserId: callerUserId,
            StartDateUtc: effectiveStartDate);

        var result = await promotionService.PurchaseAndActivatePromotionAsync(request, ct);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Promotion activation failed.")
                .SetCode(result.ErrorCode ?? "PROMOTION_ACTIVATION_FAILED")
                .Build());
        }

        if (result.Promotion == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Promotion activation succeeded but no promotion data returned.")
                .SetCode("PROMOTION_DATA_MISSING")
                .Build());
        }

        return new JobPromotionType(result.Promotion);
    }

    private Guid ResolveCallerUserId(Guid? fallbackCallerUserId = null)
        => IndiaWorks.Api.Security.AuthenticatedCaller.Require(_httpContextAccessor, fallbackCallerUserId);

}