using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E08.Implement;

public interface IJobContactPolicyService
{
    Task<ContactAvailabilityResult> CheckAvailabilityAsync(ContactAvailabilityRequest request, CancellationToken ct = default);
}
