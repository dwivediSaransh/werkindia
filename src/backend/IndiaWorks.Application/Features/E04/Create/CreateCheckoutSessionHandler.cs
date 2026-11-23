using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E04.Create.Dtos;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Application.Features.E04.Create
{
    /// <summary>
    /// Handles creating a checkout session for a subscription plan.
    /// </summary>
    public sealed class CreateCheckoutSessionHandler
    {
        private readonly IPaymentGateway _paymentGateway;

        public CreateCheckoutSessionHandler(IPaymentGateway paymentGateway)
        {
            _paymentGateway = paymentGateway;
        }

        public async Task<CreateCheckoutSessionResult> HandleAsync(CreateCheckoutSessionRequest request, CancellationToken cancellationToken)
        {
            return await _paymentGateway.CreateCheckoutSessionAsync(request, cancellationToken);
        }
    }
}