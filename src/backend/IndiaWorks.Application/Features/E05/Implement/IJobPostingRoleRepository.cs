using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobPostingRoleRepository
{
    Task AddAsync(JobPostingRole jobPostingRole, CancellationToken cancellationToken = default);
    Task<JobPostingRole?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}