using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Application.Features.E09.Implement;

public interface IJobLinkRepository
{
    Task<JobPublicLink?> GetPublicLinkByJobIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task<JobPublicLink?> GetPublicLinkByCodeAsync(string publicCode, CancellationToken cancellationToken = default);
    Task<JobPosting?> GetPostingAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task<bool> TrySaveShareAsync(JobShareLink share, JobPublicLink? newPublicLink, CancellationToken cancellationToken = default);
    Task<JobShareLink?> GetShareLinkAsync(Guid id, CancellationToken cancellationToken = default);
}
