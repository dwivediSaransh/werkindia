using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E10.Synchronize;

public interface IApplicationCrmSynchronizationService
{
    Task<ApplicationCrmSyncResult> ShortlistAsync(SynchronizeShortlistRequest request, CancellationToken ct = default);
    Task<ApplicationCrmSyncResult> RecordContactAsync(SynchronizeContactRequest request, CancellationToken ct = default);
    Task<ApplicationCrmSyncResult> RecordInterviewScheduledAsync(SynchronizeInterviewRequest request, CancellationToken ct = default);
    Task<ApplicationCrmSyncResult> RecordOfferExtendedAsync(SynchronizeOfferRequest request, CancellationToken ct = default);
    Task<ApplicationCrmSyncResult> RecordHiredAsync(SynchronizeHireRequest request, CancellationToken ct = default);
    Task<ApplicationCrmSyncResult> RecordRejectedAsync(SynchronizeRejectRequest request, CancellationToken ct = default);
}
