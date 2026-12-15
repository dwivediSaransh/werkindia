using IndiaWorks.Application.Features.E13.Implement;
using IndiaWorks.Domain.E13;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E13;

/// <summary>
/// Entity Framework implementation of <see cref="ICandidateOrganisationBlockRepository"/>.
/// </summary>
public sealed class EfCandidateOrganisationBlockRepository(AppDbContext dbContext) : ICandidateOrganisationBlockRepository
{
    public async Task<CandidateOrganisationBlock?> GetByOrganisationAndCandidateAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default) =>
        await dbContext.CandidateOrganisationBlocks
            .FirstOrDefaultAsync(
                b => b.OrganisationId == organisationId && b.CandidateProfileId == candidateProfileId,
                cancellationToken);

    public async Task AddAsync(CandidateOrganisationBlock block, CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateOrganisationBlocks.AddAsync(block, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
