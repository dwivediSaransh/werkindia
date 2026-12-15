using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E08.Implement;

public interface IJobApplicationReadinessService
{
    Task<JobApplicationReadinessResult> PrepareAsync(PrepareJobApplicationRequest request, CancellationToken ct = default);
}
