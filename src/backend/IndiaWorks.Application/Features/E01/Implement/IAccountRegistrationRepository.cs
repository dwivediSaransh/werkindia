using IndiaWorks.Application.Features.E01.Create;

namespace IndiaWorks.Application.Features.E01.Implement;

public sealed record RegisteredAccount(Guid Id, string DisplayName, bool IsNewAccount);

public interface IAccountRegistrationRepository
{
    Task<RegisteredAccount> GetOrCreateAsync(string identifier, OtpChannel channel, CancellationToken cancellationToken);
    Task<RegisteredAccount?> GetForChallengeAsync(Guid challengeId, string identifier, CancellationToken cancellationToken);
    Task MarkVerifiedAsync(Guid accountId, string identifier, CancellationToken cancellationToken);
}
