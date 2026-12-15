using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobPublicationEventRepository
{
    Task AddAsync(JobPublicationEvent @event, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobPublicationEvent>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
