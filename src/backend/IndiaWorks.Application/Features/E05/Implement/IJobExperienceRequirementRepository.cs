using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobExperienceRequirementRepository
{
    Task AddAsync(JobExperienceRequirement requirement, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobExperienceRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}