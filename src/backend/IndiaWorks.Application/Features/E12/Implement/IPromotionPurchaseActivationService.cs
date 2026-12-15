using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E12.Implement;

public interface IPromotionPurchaseActivationService
{
    Task<PromotionPurchaseActivationResult> PurchaseAndActivatePromotionAsync(
        PromotionPurchaseActivationRequest request,
        CancellationToken cancellationToken = default);
}
