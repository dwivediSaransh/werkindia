using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobEducationRequirementRepository
{
    Task AddAsync(JobEducationRequirement requirement, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobEducationRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}