using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface ICompensationPackageRepository
{
    Task AddAsync(CompensationPackage compensation, CancellationToken cancellationToken = default);
    Task<CompensationPackage?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}