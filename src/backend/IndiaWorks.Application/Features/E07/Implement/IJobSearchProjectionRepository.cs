using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement;

public interface IJobSearchProjectionRepository
{
    Task<JobSearchProjection?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task<JobSearchProjection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task UpsertAsync(JobSearchProjection projection, CancellationToken cancellationToken = default);
    Task DeleteByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobSearchProjection>> GetAllAsync(CancellationToken cancellationToken = default);
    Task TruncateAllAsync(CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
