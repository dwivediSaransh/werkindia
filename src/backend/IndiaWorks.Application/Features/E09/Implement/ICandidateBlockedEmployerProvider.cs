using System;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E09.Implement;

public interface ICandidateBlockedEmployerProvider
{
    Task<bool> IsEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken cancellationToken = default);
}

public sealed class DefaultCandidateBlockedEmployerProvider : ICandidateBlockedEmployerProvider
{
    public Task<bool> IsEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken cancellationToken = default)
    {
        // Default provider: no employer blocked unless explicitly configured in tests or policy
        return Task.FromResult(false);
    }
}
