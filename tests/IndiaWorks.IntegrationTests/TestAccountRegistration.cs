using IndiaWorks.Application.Features.E01.Create;
using IndiaWorks.Application.Features.E01.Implement;

namespace IndiaWorks.IntegrationTests;

/// <summary>Explicit server-side registration identity for transport tests, independent of the request's account hint.</summary>
internal sealed class TestAccountRegistration(IOtpChallengeRepository challenges) : IAccountRegistrationRepository
{
    public static readonly Guid AccountId = Guid.Parse("ee111111-2222-4333-8444-555555555555");
    public Task<RegisteredAccount> GetOrCreateAsync(string identifier, OtpChannel channel, CancellationToken cancellationToken)
        => Task.FromResult(new RegisteredAccount(AccountId, "Synthetic test account", true));
    public async Task<RegisteredAccount?> GetForChallengeAsync(Guid id, string identifier, CancellationToken cancellationToken)
    {
        var challenge = await challenges.GetByIdAsync(id, cancellationToken);
        return challenge is null ? null : new RegisteredAccount(challenge.AccountId, "Synthetic test account", true);
    }
    public Task MarkVerifiedAsync(Guid id, string identifier, CancellationToken cancellationToken) => Task.CompletedTask;
}
