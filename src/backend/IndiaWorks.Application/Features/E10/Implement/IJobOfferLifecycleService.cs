using System;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IJobOfferLifecycleService
{
    Task<JobOfferResult> CreateOfferAsync(CreateJobOfferRequest request, CancellationToken ct = default);
    Task<JobOfferResult> SendOfferAsync(SendJobOfferRequest request, CancellationToken ct = default);
    Task<JobOfferResult> AcceptOfferAsync(AcceptJobOfferRequest request, CancellationToken ct = default);
    Task<JobOfferResult> DeclineOfferAsync(DeclineJobOfferRequest request, CancellationToken ct = default);
    Task<JobOfferResult> WithdrawOfferAsync(WithdrawJobOfferRequest request, CancellationToken ct = default);
    Task<JobOfferResult> UpdateOfferTermsAsync(UpdateJobOfferTermsRequest request, CancellationToken ct = default);
    Task<JobOfferResult> GetOfferByIdAsync(Guid organisationId, Guid offerId, Guid callerUserId, CancellationToken ct = default);
    Task<JobOfferListResult> GetOffersByApplicationIdAsync(Guid organisationId, Guid applicationId, Guid callerUserId, CancellationToken ct = default);
}
