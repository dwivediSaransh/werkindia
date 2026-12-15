using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Application.Features.E04.Implement
{
    /// <summary>
    /// Handles cancelling the organisation's subscription.
    /// </summary>
    public sealed class CancelSubscriptionHandler
    {
        private readonly IOrganisationSubscriptionRepository _subscriptionRepository;

        public CancelSubscriptionHandler(IOrganisationSubscriptionRepository subscriptionRepository)
        {
            _subscriptionRepository = subscriptionRepository;
        }

        public async Task<bool> HandleAsync(Guid organisationId, CancellationToken cancellationToken)
        {
            var subscription = await _subscriptionRepository.GetActiveSubscriptionByOrganisationIdAsync(organisationId, cancellationToken);
            if (subscription == null)
            {
                throw new InvalidOperationException("No active subscription found.");
            }

            subscription.SetCancelAtPeriodEnd(true);
            await _subscriptionRepository.UpdateAsync(subscription, cancellationToken);
            return true;
        }
    }
}