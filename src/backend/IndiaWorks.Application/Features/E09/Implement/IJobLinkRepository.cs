using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Application.Features.E09.Implement;

public interface IJobLinkRepository
{
    Task<JobPublicLink?> GetPublicLinkByJobIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task<JobPublicLink?> GetPublicLinkByCodeAsync(string publicCode, CancellationToken cancellationToken = default);
    Task AddPublicLinkAsync(JobPublicLink link, CancellationToken cancellationToken = default);
    Task AddShareLinkAsync(JobShareLink link, CancellationToken cancellationToken = default);
    Task<JobShareLink?> GetShareLinkAsync(Guid id, CancellationToken cancellationToken = default);
}
