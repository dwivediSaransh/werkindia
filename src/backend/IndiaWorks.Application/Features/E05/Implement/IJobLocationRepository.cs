using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobLocationRepository
{
    Task AddAsync(JobLocation jobLocation, CancellationToken cancellationToken = default);
    Task<JobLocation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobLocation>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}