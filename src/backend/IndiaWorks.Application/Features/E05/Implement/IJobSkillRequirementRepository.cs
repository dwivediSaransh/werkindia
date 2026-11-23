using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobSkillRequirementRepository
{
    Task AddAsync(JobSkillRequirement requirement, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobSkillRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}