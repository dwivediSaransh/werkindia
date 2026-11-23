using System.Security.Cryptography;
using System.Text;
using IndiaWorks.Application.Features.E01;
using IndiaWorks.Application.Features.E01.Create;
using IndiaWorks.Application.Features.E01.Implement;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories;

public sealed class AccountRegistrationRepository(AppDbContext db) : IAccountRegistrationRepository
{
    public async Task<RegisteredAccount> GetOrCreateAsync(string identifier, OtpChannel channel, CancellationToken cancellationToken)
    {
        var provider = channel == OtpChannel.Email ? "Email" : "Phone";
        var resource = "IndiaWorks.Account." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(provider + ":" + identifier)));
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000; IF @result < 0 THROW 50001, 'Account registration is busy.', 1;", cancellationToken);

        var existing = await db.LoginIdentifiers.SingleOrDefaultAsync(x => x.Provider == provider && x.Identifier == identifier, cancellationToken);
        if (existing is not null)
        {
            var account = await db.UserAccounts.SingleAsync(x => x.Id == existing.AccountId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(account.Id, account.DisplayName, existing.VerifiedOn is null);
        }

        var created = CreateUserAccountHandler.Handle(new CreateUserAccountCommand("Account " + Guid.NewGuid().ToString("N"), provider, identifier)).Account;
        db.UserAccounts.Add(created);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(created.Id, created.DisplayName, true);
    }

    public async Task<RegisteredAccount?> GetForChallengeAsync(Guid challengeId, string identifier, CancellationToken cancellationToken)
    {
        return await (
            from challenge in db.OtpChallenges
            join login in db.LoginIdentifiers on challenge.AccountId equals login.AccountId
            join account in db.UserAccounts on login.AccountId equals account.Id
            where challenge.Id == challengeId && login.Identifier == identifier
            select new RegisteredAccount(account.Id, account.DisplayName, login.VerifiedOn == null)
        ).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task MarkVerifiedAsync(Guid accountId, string identifier, CancellationToken cancellationToken)
    {
        var login = await db.LoginIdentifiers.SingleAsync(x => x.AccountId == accountId && x.Identifier == identifier, cancellationToken);
        if (login.VerifiedOn is null)
        {
            login.MarkVerified();
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
