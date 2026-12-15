using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E07.Implement
{
    public interface ICandidateProfileRepository
    {
        Task<CandidateProfile?> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}