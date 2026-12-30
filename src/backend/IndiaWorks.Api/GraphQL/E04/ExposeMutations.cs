using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Application.Features.E04.Create.Dtos;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Api.GraphQL.E04.Types;

namespace IndiaWorks.Api.GraphQL.E04;

/// <summary>
/// GraphQL mutations for candidate unlock operations.
/// </summary>
[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class UnlockCandidateProfileMutations
{
    /// <summary>
    /// Unlocks a candidate profile for an organisation member.
    /// </summary>
    /// <param name="input">The input containing organisation, candidate, and caller details.</param>
    /// <param name="unlockDecisionService">Service for making candidate unlock decisions.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The result of the unlock candidate profile operation.</returns>
    public async Task<UnlockCandidateProfileResult> UnlockCandidateProfile(
        UnlockCandidateProfileInput input,
        [Service] CandidateUnlockDecisionService unlockDecisionService,
        CancellationToken cancellationToken)
    {
        // Map GraphQL input to service request
        var request = new ProvisionCandidateUnlockRequest(
            OrganisationId: input.OrganisationId,
            CallerUserId: input.CallerUserId,
            CandidateProfileId: input.CandidateProfileId,
            IdempotencyKey: input.IdempotencyKey);

        // Call the service
        var serviceResult = await unlockDecisionService.HandleAsync(request, cancellationToken);

        // Map service result to GraphQL result
        return new UnlockCandidateProfileResult
        {
            Success = serviceResult.Success,
            AccessSource = serviceResult.AccessSource,
            FreeLimit = serviceResult.FreeLimit,
            FreeUsed = serviceResult.FreeUsed,
            FreeRemaining = serviceResult.FreeRemaining,
            PaywallRequired = serviceResult.PaywallRequired,
            ErrorCode = serviceResult.ErrorCode,
            ErrorMessage = serviceResult.ErrorMessage
        };
    }
    [GraphQLDescription("Creates a checkout session for a subscription plan.")]
    public async Task<CreateCheckoutSessionResultType> CreateCheckoutSession(
        CreateCheckoutSessionInputType input,
        [Service] SubscriptionCheckoutService handler,
        [Service] ISubscriptionPlanRepository planRepository,
        CancellationToken cancellationToken)
    {
        // Look up the plan by code to validate and get the plan Id
        var plan = await planRepository.GetByCodeAsync(input.PlanCode, cancellationToken);
        if (plan == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Invalid plan code.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var result = await handler.StartAsync(input.OrganisationId, plan.Id, cancellationToken);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.Message ?? "Checkout could not be started.")
                .SetCode(result.ErrorCode)
                .Build());
        }

        return new CreateCheckoutSessionResultType
        {
            CheckoutUrl = result.CheckoutUrl ?? "",
            SessionId = result.CheckoutId?.ToString() ?? "",
            ProviderSessionId = result.ProviderSessionId ?? "",
            Success = result.Success,
            ErrorCode = result.ErrorCode ?? "",
            ErrorMessage = result.Message ?? ""
        };
    }

    public Task<SubscriptionCheckoutResult> ConfirmCheckout(Guid organisationId, Guid checkoutId,
        [Service] SubscriptionCheckoutService service, CancellationToken cancellationToken)
        => service.ConfirmAsync(organisationId, checkoutId, cancellationToken);

    [GraphQLDescription("Cancels an unpaid checkout after confirming its status with the payment provider.")]
    public Task<SubscriptionCheckoutResult> CancelCheckout(
        Guid organisationId,
        Guid checkoutId,
        [Service] SubscriptionCheckoutService service,
        CancellationToken cancellationToken)
        => service.CancelAsync(organisationId, checkoutId, cancellationToken);

    [GraphQLDescription("Changes the organisation's subscription to a new plan.")]
    public async Task<OrganisationSubscriptionType> ChangePlan(
        ChangePlanInputType input,
        [Service] ChangePlanHandler handler,
        [Service] ISubscriptionPlanRepository planRepository,
        CancellationToken cancellationToken)
    {
        // Plan grants are owned by verified payment fulfillment, never by a client plan switch.
        await Task.CompletedTask;
        throw new GraphQLException(ErrorBuilder.New().SetCode("PAYMENT_REQUIRED").SetMessage("Complete checkout to activate a paid plan.").Build());
    }

    [GraphQLDescription("Cancels the organisation's subscription at the end of the current period.")]
    public async Task<bool> CancelSubscription(
        Guid organisationId,
        [Service] IOrganisationSubscriptionRepository subscriptionRepository,
        CancellationToken cancellationToken)
    {
        var subscription = await subscriptionRepository.GetActiveSubscriptionByOrganisationIdAsync(organisationId, cancellationToken);
        if (subscription == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("No active subscription found.")
                .SetCode("FORBIDDEN")
                .Build());
        }

        subscription.SetCancelAtPeriodEnd(true);
        await subscriptionRepository.UpdateAsync(subscription, cancellationToken);
        await subscriptionRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    [GraphQLDescription("Purchases an add-on credit bundle and returns a redirect URL for payment completion.")]
    public async Task<PurchaseAddOnResultType> PurchaseAddOn(
        PurchaseAddOnInputType input,
        [Service] PurchaseAddOnHandler handler,
        CancellationToken cancellationToken)
    {
        // Map GraphQL input to service request
        var request = new PurchaseAddOnRequest
        {
            AddOnType = input.AddOnType,
            Quantity = input.Quantity,
            OrganisationId = input.OrganisationId,
            Currency = input.Currency
        };

        // Call the service
        var serviceResult = await handler.HandleAsync(request, cancellationToken);

        // Map service result to GraphQL result
        return new PurchaseAddOnResultType
        {
            IsSuccessful = serviceResult.IsSuccessful,
            InboxId = serviceResult.InboxId,
            RedirectUrl = serviceResult.RedirectUrl,
            ErrorCode = serviceResult.ErrorCode,
            ErrorMessage = serviceResult.ErrorMessage
        };
    }
}