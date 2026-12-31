using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Domain.E04;
using Microsoft.EntityFrameworkCore;
using System.Transactions;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E04;

public sealed class EfOrganisationCandidateUnlockRepository(AppDbContext dbContext) : IOrganisationCandidateUnlockRepository
{
    public async Task<OrganisationCandidateUnlock?> GetByOrganisationAndCandidateAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.OrganisationCandidateUnlocks
            .FirstOrDefaultAsync(u => u.OrganisationId == organisationId && u.CandidateProfileId == candidateProfileId, cancellationToken);
    }

    public async Task AddAsync(OrganisationCandidateUnlock unlock, CancellationToken cancellationToken = default)
    {
        await dbContext.OrganisationCandidateUnlocks.AddAsync(unlock, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfOrganisationCommercialAccessStateRepository(AppDbContext dbContext) : IOrganisationCommercialAccessStateRepository
{
    public async Task<OrganisationCommercialAccessState?> GetByOrganisationIdAsync(
        Guid organisationId,
        CancellationToken cancellationToken = default)
    {
        if (Transaction.Current is not null && dbContext.Database.IsSqlServer())
        {
            // Hold the organisation quota row through the unlock decision to prevent competing reads from upgrading their locks.
            return await dbContext.OrganisationCommercialAccessStates
                .FromSqlInterpolated($"SELECT * FROM dbo.OrganisationCommercialAccessStates WITH (UPDLOCK) WHERE OrganisationId = {organisationId}")
                .SingleOrDefaultAsync(cancellationToken);
        }

        return await dbContext.OrganisationCommercialAccessStates
            .FirstOrDefaultAsync(s => s.OrganisationId == organisationId, cancellationToken);
    }

    public async Task<OrganisationCommercialAccessState> InitializeLifetimeAllowanceAsync(
        Guid organisationId, CancellationToken cancellationToken)
    {
        // The serializable decision holds the quota key (or its missing-key range) before provisioning.
        var used = await dbContext.OrganisationCandidateUnlocks.CountAsync(
            row => row.OrganisationId == organisationId && row.Source == UnlockSource.FreeAllowance,
            cancellationToken);
        var state = OrganisationCommercialAccessState.Create(
            organisationId, OrganisationCommercialAccessState.LifetimeFreeUnlockLimit, ResetCadence.None);
        state.SetProvisioned();
        for (var index = 0; index < used; index++)
            state.IncrementUsed();
        dbContext.OrganisationCommercialAccessStates.Add(state);
        return state;
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfCandidatePaywallEventRepository(AppDbContext dbContext) : ICandidatePaywallEventRepository
{
    public async Task AddAsync(CandidatePaywallEvent paywallEvent, CancellationToken cancellationToken = default)
    {
        await dbContext.CandidatePaywallEvents.AddAsync(paywallEvent, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
