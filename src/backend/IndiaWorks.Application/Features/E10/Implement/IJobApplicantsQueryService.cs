using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IJobApplicantsQueryService
{
    Task<JobApplicantsQueryResult> QueryApplicantsAsync(
        JobApplicantsQueryRequest request,
        CancellationToken ct = default);
}
