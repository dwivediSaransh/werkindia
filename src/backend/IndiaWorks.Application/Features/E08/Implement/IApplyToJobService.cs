using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E08.Implement;

public interface IApplyToJobService
{
    Task<ApplyToJobResult> ApplyAsync(ApplyToJobRequest request, CancellationToken ct = default);
}
