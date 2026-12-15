using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobCredentialRequirementRepository
{
    Task AddAsync(JobCredentialRequirement requirement, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobCredentialRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}