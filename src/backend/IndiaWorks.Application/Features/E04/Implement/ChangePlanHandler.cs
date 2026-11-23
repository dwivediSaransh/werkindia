using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Application.Features.E04.Implement
{
    /// <summary>
    /// Handles changing the organisation's subscription plan.
    /// </summary>
    public sealed class ChangePlanHandler
    {
        private readonly IOrganisationSubscriptionRepository _subscriptionRepository;
        private readonly ISubscriptionPlanRepository _planRepository;

        public ChangePlanHandler(IOrganisationSubscriptionRepository subscriptionRepository, ISubscriptionPlanRepository planRepository)
        {
            _subscriptionRepository = subscriptionRepository;
            _planRepository = planRepository;
        }

        public async Task<OrganisationSubscription> HandleAsync(Guid organisationId, Guid newPlanId, CancellationToken cancellationToken)
        {
            var subscription = await _subscriptionRepository.GetActiveSubscriptionByOrganisationIdAsync(organisationId, cancellationToken);
            if (subscription == null)
            {
                throw new InvalidOperationException("No active subscription found.");
            }

            // Validate that the new plan exists
            var plan = await _planRepository.GetByIdAsync(newPlanId, cancellationToken);
            if (plan == null)
            {
                throw new InvalidOperationException($"Plan with id '{newPlanId}' not found.");
            }

            subscription.ChangePlan(newPlanId);
            await _subscriptionRepository.UpdateAsync(subscription, cancellationToken);
            return subscription;
        }
    }
}