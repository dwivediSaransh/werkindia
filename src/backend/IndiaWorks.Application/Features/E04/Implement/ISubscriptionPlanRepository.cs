using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Application.Features.E04.Implement
{
    /// <summary>
    /// Repository for subscription plan operations.
    /// </summary>
    public interface ISubscriptionPlanRepository
    {
        /// <summary>
        /// Gets the subscription plan by its identifier.
        /// </summary>
        Task<SubscriptionPlan?> GetByIdAsync(Guid planId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all active subscription plans.
        /// </summary>
        Task<IReadOnlyList<SubscriptionPlan>> GetActivePlansAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the subscription plan by its code.
        /// </summary>
        Task<SubscriptionPlan?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    }
}