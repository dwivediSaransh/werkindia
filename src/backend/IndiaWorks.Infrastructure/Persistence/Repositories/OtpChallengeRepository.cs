using IndiaWorks.Domain.E01;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Application.Features.E01.Implement;
using Microsoft.Data.SqlClient;

namespace IndiaWorks.Infrastructure.Persistence.Repositories;

public sealed class OtpChallengeRepository(AppDbContext db) : IndiaWorks.Application.Features.E01.Implement.IOtpChallengeRepository
{
    public async Task RetireForResendAsync(Guid accountId, OtpPurpose purpose, CancellationToken cancellationToken = default)
    {
        await db.OtpChallenges.Where(x => x.AccountId == accountId && x.Purpose == purpose && x.ConsumedOn == null &&
                (x.ExpiresOn <= DateTime.UtcNow || x.ResendWindowStartsOn <= DateTime.UtcNow))
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.ConsumedOn, DateTime.UtcNow), cancellationToken);
    }
    public async Task AddAsync(OtpChallenge challenge, CancellationToken cancellationToken = default)
    {
        await db.OtpChallenges
            .Where(x => x.AccountId == challenge.AccountId && x.Purpose == challenge.Purpose &&
                        x.ConsumedOn == null && x.ExpiresOn <= DateTime.UtcNow)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.ConsumedOn, DateTime.UtcNow), cancellationToken);
        db.OtpChallenges.Add(challenge);
        try
        {
            await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.Entry(challenge).State = EntityState.Detached;
            throw new ActiveOtpChallengeException();
        }
    }

    public async Task<OtpChallenge?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await db.OtpChallenges.FindAsync([id], cancellationToken);
    }

    public async Task<OtpChallenge?> GetActiveByAccountAndPurposeAsync(
        Guid accountId,
        OtpPurpose purpose,
        CancellationToken cancellationToken = default)
    {
        return await db.OtpChallenges
            .AsNoTracking()
            .FirstOrDefaultAsync(c =>
                c.AccountId == accountId &&
                c.Purpose == purpose &&
                c.ConsumedOn == null &&
                c.ExpiresOn > DateTime.UtcNow,
                cancellationToken);
    }

    public async Task<OtpChallenge?> GetAnyByAccountAndPurposeAsync(
        Guid accountId,
        OtpPurpose purpose,
        CancellationToken cancellationToken = default)
    {
        return await db.OtpChallenges
            .AsNoTracking()
            .FirstOrDefaultAsync(c =>
                c.AccountId == accountId &&
                c.Purpose == purpose,
                cancellationToken);
    }

    public async Task<bool> ExistsActiveByAccountAndPurposeAsync(
        Guid accountId,
        OtpPurpose purpose,
        CancellationToken cancellationToken = default)
    {
        return await db.OtpChallenges
            .AnyAsync(c =>
                c.AccountId == accountId &&
                c.Purpose == purpose &&
                c.ConsumedOn == null &&
                c.ExpiresOn > DateTime.UtcNow,
                cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await db.SaveChangesAsync(cancellationToken);
    }
}
