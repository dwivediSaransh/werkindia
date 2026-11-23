using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobPostingRepository
{
    Task<IReadOnlyList<EmployerJobSummary>> GetEmployerJobsAsync(Guid organisationId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<EmployerJobSummary>>([]);
    Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default);
    Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<JobPosting>>(Array.Empty<JobPosting>());
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
