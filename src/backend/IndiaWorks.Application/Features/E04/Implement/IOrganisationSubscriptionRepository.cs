using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Application.Features.E04.Implement
{
    /// <summary>
    /// Repository for organisation subscription operations.
    /// </summary>
    public interface IOrganisationSubscriptionRepository
    {
        /// <summary>
        /// Gets the organisation subscription by its identifier.
        /// </summary>
        Task<OrganisationSubscription?> GetByIdAsync(Guid subscriptionId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the active subscription for an organisation.
        /// Note: This method is duplicated in IEntitlementEvaluatorRepository for convenience.
        /// Consider using IEntitlementEvaluatorRepository.GetActiveSubscriptionAsync for the single source of truth.
        /// </summary>
        Task<OrganisationSubscription?> GetActiveSubscriptionByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets organisation subscriptions by their statuses.
        /// </summary>
        Task<IReadOnlyList<OrganisationSubscription>> GetByStatusAsync(IEnumerable<SubscriptionStatus> statuses, CancellationToken cancellationToken = default);

        /// <summary>
        /// Adds a new organisation subscription.
        /// </summary>
        Task AddAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an existing organisation subscription.
        /// </summary>
        Task UpdateAsync(OrganisationSubscription subscription, CancellationToken cancellationToken = default);

        /// <summary>
        /// Saves changes to the context.
        /// </summary>
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}