using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobLanguageRequirementRepository
{
    Task AddAsync(JobLanguageRequirement requirement, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobLanguageRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}